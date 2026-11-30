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
        public void Serialize(NetDataWriter w)
        {
            w.Put(Actor); w.Put(Shield); w.Put(Raised); w.Put(Body); w.Put(Window);
        }
        public void Deserialize(NetDataReader r)
        {
            Actor = r.GetInt(); Shield = r.GetString(64); Raised = r.GetBool();
            Body = r.GetFloat(); Window = r.GetFloat();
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
