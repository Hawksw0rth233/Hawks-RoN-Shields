using Fika.Core.Networking.LiteNetLib.Utils;

namespace Hawks.Shields.Fika
{
    public struct ShieldSnapshotRequest : INetSerializable
    {
        public int Actor;
        public void Serialize(NetDataWriter writer) => writer.Put(Actor);
        public void Deserialize(NetDataReader reader) => Actor = reader.GetInt();
    }

    public struct ShieldStatePacket : INetSerializable
    {
        public int Actor;
        public string Shield;
        public bool Raised;
        public float Body, Window;
        public byte Lamp;
        public ushort Phase;
        public string Cracks;
        public bool Valid => Lamp <= 2 && (Raised || Lamp == 0)
            && (Lamp == 2 ? (Phase < 500 || Phase is >= 2000 and < 8000 or >= 10000 and < 12000) : Phase == 0) && (Cracks?.Length ?? 0) <= 344;
        public void Serialize(NetDataWriter w)
        {
            w.Put(Actor); w.Put(Shield); w.Put(Raised); w.Put(Body); w.Put(Window);
            w.Put(Lamp); w.Put(Phase); w.Put(Cracks ?? "");
        }
        public void Deserialize(NetDataReader r)
        {
            Actor = r.GetInt(); Shield = r.GetString(64); Raised = r.GetBool();
            Body = r.GetFloat(); Window = r.GetFloat();
            Lamp = r.GetByte(); Phase = r.GetUShort(); Cracks = r.GetString(344);
        }
    }

    public struct ShieldHitPacket : INetSerializable
    {
        public int Shooter, Target;
        public string Shield;
        public bool Glass;
        public float Wear, U, V;
        public void Serialize(NetDataWriter w)
        {
            w.Put(Shooter); w.Put(Target); w.Put(Shield); w.Put(Glass);
            w.Put(Wear); w.Put(U); w.Put(V);
        }
        public void Deserialize(NetDataReader r)
        {
            Shooter = r.GetInt(); Target = r.GetInt(); Shield = r.GetString(64);
            Glass = r.GetBool(); Wear = r.GetFloat(); U = r.GetFloat(); V = r.GetFloat();
        }
    }
}
