using System;
using UnityEngine;

namespace Hawks.RonShields
{
    // Bind the animated hand on this pistol prefab to the player's right digits.
    // Never copy the palm itself, or assume both skeletons have the same child order.
    internal sealed class SidearmFingers
    {
        const string PalmPath = "Base HumanRCollarbone/Base HumanRUpperarm/Base HumanRForearm1/"
            + "Base HumanRForearm2/Base HumanRForearm3/Base HumanRPalm";
        readonly Transform[] source = new Transform[15];
        readonly Transform[] target = new Transform[15];
        Transform marker, palm;
        bool bound;

        internal void Reset()
        {
            marker = palm = null;
            bound = false;
            Array.Clear(source, 0, source.Length);
            Array.Clear(target, 0, target.Length);
        }

        internal void Bind(Transform grip, Transform hand)
        {
            if (marker == grip && palm == hand && (!bound || (source[0] && target[0]))) return;
            Reset();
            if (!hand || !grip) return;
            marker = grip;
            palm = hand;
            Transform modelPalm = null;
            for (var node = grip.parent; node; node = node.parent)
            {
                modelPalm = node.Find(PalmPath);
                if (modelPalm || node.name.EndsWith(".generated", StringComparison.Ordinal)) break;
            }
            if (!modelPalm || modelPalm == hand) return;
            for (int finger = 1; finger <= 5; finger++)
            {
                var from = modelPalm;
                var to = hand;
                for (int joint = 1; joint <= 3; joint++)
                {
                    string name = "Base HumanRDigit" + finger + joint;
                    from = from.Find(name);
                    to = to.Find(name);
                    if (!from || !to || from == to) return;
                    int index = (finger - 1) * 3 + joint - 1;
                    source[index] = from;
                    target[index] = to;
                }
            }
            bound = true;
        }

        internal void Apply()
        {
            if (!bound || !marker || !palm) return;
            for (int i = 0; i < source.Length; i++)
                if (!source[i] || !target[i]) { Reset(); return; }
            for (int i = 0; i < source.Length; i++)
                target[i].localRotation = source[i].localRotation;
        }
    }
}
