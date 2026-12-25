using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hawks.RonShields
{
    // One projected beam per shield. Lens faces use the model's local coordinates.
    internal sealed class ShieldLamp
    {
        readonly bool vm, flash;
        const float FlashHold = .1f, FlashFade = .5f;
        static readonly Color LensPeak = new Color(2.6f, 2.9f, 3f, 1f);
        float flashEnd;
        // Only local input calls Toggle. Keep the cooldown across holstering.
        static float nextFlash;
        readonly GameObject emitter;
        readonly Light beam;
        Mesh lenses;
        Material glow;
        // 0 = off, 1 = steady, 2 = VM strobe. Only transitions are sent.
        internal byte Mode { get; private set; }
        internal ushort Phase { get; private set; }
        // Two seconds cover all half-Hz steps. Keep the legacy 2 Hz phase in 0..499.
        static int ClockMs => (int)((System.DateTime.UtcNow.Ticks / System.TimeSpan.TicksPerMillisecond) % 2000);
        static int Rate => Mathf.Clamp(Mathf.RoundToInt(ShieldSettings.StrobeHz.Value * 2f), 1, 5);
        static ushort Encode(int rate, int start) =>
            (ushort)(rate == 4 ? start % 500 : rate * 2000 + start);
        static int Cycle(int now, ushort phase)
        {
            int rate = phase < 500 ? 4 : phase / 2000;
            return ((now + 2000 - phase % 2000) * rate) % 2000;
        }
        internal void Retime()
        {
            if (Mode != 2) return;
            int now = ClockMs, rate = Rate;
            int elapsed = Cycle(now, Phase) / rate;
            Set(2, Encode(rate, (now + 2000 - elapsed) % 2000));
        }
        int lastPress = -1;

        internal ShieldLamp(GameObject prop, bool vm, bool flash = false)
        {
            this.vm = vm;
            this.flash = flash;
            emitter = new GameObject(flash ? "G52 flash" : vm ? "Vant VM lamp" : "HRT lamp");
            emitter.SetActive(false);
            emitter.transform.SetParent(prop.transform, false);
            emitter.transform.localPosition = flash ? new Vector3(0f, 0f, .096f) : vm
                ? new Vector3(-.00408f, .1043f, .130f)
                : new Vector3(-.001f, .400f, .094f);
            beam = emitter.AddComponent<Light>();
            beam.type = LightType.Spot;
            beam.range = vm ? 32f : 28f;
            beam.spotAngle = flash || vm ? 54f : 36f;
            beam.intensity = flash ? 12f : vm ? 5f : 3f;
            beam.shadows = LightShadows.None;
            beam.color = new Color(.94f, .97f, 1f);
            beam.enabled = true;
            var shader = Shader.Find("Unlit/Color");
            if (!shader || !shader.isSupported) shader = Shader.Find("Sprites/Default");
            if (!shader || !shader.isSupported) return;
            glow = new Material(shader) { name = "Shield lens glow", color = LensPeak };
            if (flash)
            {
                lenses = Object.Instantiate(prop.transform.Find("FlashLens").GetComponent<MeshFilter>().sharedMesh);
                var points = lenses.vertices;
                for (int i = 0; i < points.Length; i++)
                    points[i] += Vector3.forward * .001f - emitter.transform.localPosition;
                lenses.vertices = points;
                lenses.RecalculateBounds();
            }
            else lenses = BuildLenses(vm, emitter.transform.localPosition);
            emitter.layer = prop.layer;
            emitter.AddComponent<MeshFilter>().sharedMesh = lenses;
            var renderer = emitter.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = glow;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        static Mesh BuildLenses(bool vm, Vector3 origin)
        {
            var vertices = new List<Vector3>();
            var faces = new List<int>();
            if (vm)
            {
                // Five recessed circles measured on the 115% VM, left to right.
                const int sides = 32;
                foreach (var x in new[] { -.1443f, -.0741f, -.00408f, .0654f, .1357f })
                {
                    var center = new Vector3(x, .1043f, .113f) - origin;
                    int first = vertices.Count;
                    vertices.Add(center);
                    for (int i = 0; i < sides; i++)
                    {
                        float a = i * (2f * Mathf.PI / sides);
                        vertices.Add(center + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * .025f);
                        faces.Add(first);
                        faces.Add(first + 1 + i);
                        faces.Add(first + 1 + (i + 1) % sides);
                    }
                }
            }
            else
            {
                var center = new Vector3(-.001f, .400f, .085f) - origin;
                vertices.Add(center + new Vector3(-.064f, -.014f));
                vertices.Add(center + new Vector3(.064f, -.014f));
                vertices.Add(center + new Vector3(.064f, .014f));
                vertices.Add(center + new Vector3(-.064f, .014f));
                faces.AddRange(new[] { 0, 1, 2, 0, 2, 3 });
            }
            var colors = new Color[vertices.Count];
            System.Array.Fill(colors, Color.white);
            var mesh = new Mesh
            {
                name = "Shield lamp faces",
                vertices = vertices.ToArray(),
                colors = colors,
                triangles = faces.ToArray()
            };
            mesh.RecalculateBounds();
            return mesh;
        }

        internal void Toggle()
        {
            if (lastPress == Time.frameCount || !emitter) return;
            lastPress = Time.frameCount;
            if (flash)
            {
                if (Time.time < nextFlash) return;
                nextFlash = Time.time + 7f;
                Set(1, 0);
                return;
            }
            byte next = (byte)((Mode + 1) % (vm ? 3 : 2));
            Set(next, next == 2 ? Encode(Rate, ClockMs) : (ushort)0);
        }

        internal void Set(byte mode, ushort phase)
        {
            if (flash && mode == 1 && Mode != 1)
            {
                flashEnd = Time.time + FlashHold + FlashFade;
                if (glow) glow.color = LensPeak;
                if (beam) beam.intensity = 12f;
            }
            if (mode != Mode) exposed = false;
            Mode = mode == 1 || (vm && mode == 2 && (phase < 500 || phase is >= 2000 and < 8000 or >= 10000 and < 12000)) ? mode : (byte)0;
            Phase = Mode == 2 ? phase : (ushort)0;
            if (!emitter) return;
            if (Mode == 2) TickPulse();
            else if (emitter.activeSelf != (Mode == 1)) emitter.SetActive(Mode == 1);
        }

        bool exposed;
        internal void TickPulse(EFT.Player wearer = null)
        {
            if (flash && Mode == 1 && emitter)
            {
                float remaining = Mathf.Clamp01((flashEnd - Time.time) / FlashFade);
                float brightness = remaining * remaining;
                beam.intensity = 12f * brightness;
                if (glow) glow.color = new Color(LensPeak.r * brightness, LensPeak.g * brightness, LensPeak.b * brightness, 1f);
                if (Time.time >= flashEnd)
                {
                    Off();
                    if (wearer && wearer.IsYourPlayer) ShieldLink.NotifyPose(wearer);
                }
                else if (!exposed && wearer && emitter.activeInHierarchy)
                {
                    exposed = true;
                    VmDazzle.Pulse(wearer, emitter.transform, true);
                    G52Flash.Play(emitter.transform);
                }
                return;
            }
            if (Mode != 2 || !emitter) return;
            bool lit = Cycle(ClockMs, Phase) < 1000;
            if (emitter.activeSelf != lit) emitter.SetActive(lit);
            if (!lit) exposed = false;
            // Network callbacks update appearance only. Evaluate the beam after pose placement.
            if (!lit || exposed || !wearer || !emitter.activeInHierarchy) return;
            exposed = true;
            VmDazzle.Pulse(wearer, emitter.transform);
        }

        internal void Off()
        {
            Set(0, 0);
        }

        internal void Release()
        {
            Off();
            if (lenses) Object.Destroy(lenses);
            if (glow) Object.Destroy(glow);
            // The owning shield destroys the emitter with the rest of its hierarchy.
        }
    }
}
