using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Text;

namespace Touchline.Core
{
    // Binary career save (format "TLSB" v1). Pure C#, no JsonUtility, so it can run on any thread from a CareerSaveSnapshot.
    //
    // File:  "TLSB" | version byte | int32 meta length | meta (JSON header for the launch menu) | gzip stream of sections
    // Sections (tag byte): 1 career (everything but the three big lists), 2 changed players, 3 contracts, 4 fixtures, 0 end.
    // Each section has its own string table and type table. Objects follow Unity's serialization model (public or
    // [SerializeField] fields, no polymorphism, null string -> "", null list -> empty, null object -> default object) so a
    // loaded career equals what JsonUtility would have given. Every object type is written with its field names and
    // value kinds the first time it appears, so added, removed or reordered fields still load (missing fields keep the
    // constructor default, unknown ones are skipped).
    // Independent copy of a data object for a save snapshot, written by hand (MemberwiseClone plus its nested objects), without reflection.
    public interface ISaveCopy { object SaveCopy(); }

    internal static class SaveKind { public const byte Bool=1,Int=2,Long=3,Float=4,Double=5,String=6,Enum=7,Object=8,List=9,Array=10; }

    internal sealed class SaveDesc
    {
        public byte kind;public SaveDesc elem;public Type type;public TypeCode code;
        TypeModel model;
        public TypeModel Model=>model??(model=TypeModel.Of(type));
        public bool Same(SaveDesc o)=>kind==o.kind&&(elem==null||o.elem==null?elem==o.elem:elem.Same(o.elem));
        public void Write(SaveWriter w){w.Byte(kind);if(elem!=null)elem.Write(w);}
        public static SaveDesc Read(SaveReader r){var d=new SaveDesc{kind=(byte)r.Byte()};if(d.kind==SaveKind.List||d.kind==SaveKind.Array)d.elem=Read(r);return d;}

        static readonly Dictionary<Type,SaveDesc> cache=new Dictionary<Type,SaveDesc>();
        // Null when Unity would not serialize a field of this type (dictionaries, interfaces, lists of lists...).
        public static SaveDesc Of(Type t)
        {
            lock(cache){
                if(cache.TryGetValue(t,out var d))return d;
                d=Build(t);cache[t]=d;return d;
            }
        }
        static SaveDesc Build(Type t)
        {
            if(t==typeof(bool))return new SaveDesc{kind=SaveKind.Bool,type=t};
            if(t==typeof(string))return new SaveDesc{kind=SaveKind.String,type=t};
            if(t==typeof(float))return new SaveDesc{kind=SaveKind.Float,type=t};
            if(t==typeof(double))return new SaveDesc{kind=SaveKind.Double,type=t};
            if(t.IsEnum)return new SaveDesc{kind=SaveKind.Enum,type=t};
            if(t.IsPrimitive){
                switch(Type.GetTypeCode(t)){
                    case TypeCode.Byte:case TypeCode.SByte:case TypeCode.Int16:case TypeCode.UInt16:case TypeCode.Int32:case TypeCode.UInt32:case TypeCode.Char:return new SaveDesc{kind=SaveKind.Int,type=t,code=Type.GetTypeCode(t)};
                    case TypeCode.Int64:case TypeCode.UInt64:return new SaveDesc{kind=SaveKind.Long,type=t,code=Type.GetTypeCode(t)};
                    default:return null;
                }
            }
            if(t.IsArray){
                if(t.GetArrayRank()!=1)return null;
                var e=Of(t.GetElementType());if(e==null||e.kind==SaveKind.List||e.kind==SaveKind.Array)return null;
                return new SaveDesc{kind=SaveKind.Array,type=t,elem=e};
            }
            if(t.IsGenericType&&t.GetGenericTypeDefinition()==typeof(List<>)){
                var e=Of(t.GetGenericArguments()[0]);if(e==null||e.kind==SaveKind.List||e.kind==SaveKind.Array)return null;
                return new SaveDesc{kind=SaveKind.List,type=t,elem=e};
            }
            if(t.IsValueType)return new SaveDesc{kind=SaveKind.Object,type=t};
            if(t.IsClass&&!t.IsAbstract&&t.IsSerializable&&!t.IsGenericType&&!typeof(IEnumerable).IsAssignableFrom(t)&&!typeof(UnityEngine.Object).IsAssignableFrom(t))
                return new SaveDesc{kind=SaveKind.Object,type=t};
            return null;
        }
    }

    internal sealed class SaveField { public FieldInfo info;public string name;public SaveDesc desc; }
    internal sealed class TypeModel
    {
        public Type type;public SaveField[] fields;public Dictionary<string,int> index;
        static readonly Dictionary<Type,TypeModel> cache=new Dictionary<Type,TypeModel>();
        // Written separately (as their own sections, from the snapshot) or only used by the older compact format.
        internal static bool IsSkipped(FieldInfo f)=>Skipped(f);
        static bool Skipped(FieldInfo f)=>f.DeclaringType==typeof(CareerWorld)&&(f.Name=="rosterChanges"||f.Name=="contracts"||f.Name=="fixtures"||f.Name.StartsWith("compact",StringComparison.Ordinal))
            ||f.DeclaringType==typeof(AiDepthState)&&f.Name=="statRows";
        public static TypeModel Of(Type t)
        {
            lock(cache){
                if(cache.TryGetValue(t,out var m))return m;
                m=new TypeModel{type=t};cache[t]=m;
                var list=new List<SaveField>();
                foreach(var f in CompactSave.Fields(t)){if(Skipped(f))continue;var d=SaveDesc.Of(f.FieldType);if(d!=null)list.Add(new SaveField{info=f,name=f.Name,desc=d});}
                m.fields=list.ToArray();m.index=new Dictionary<string,int>();for(int i=0;i<m.fields.Length;i++)m.index[m.fields[i].name]=i;
                return m;
            }
        }
    }

    public sealed class SaveWriter
    {
        readonly Stream sink;readonly byte[] buf;int pos;
        readonly Dictionary<string,int> strings=new Dictionary<string,int>(StringComparer.Ordinal);
        readonly Dictionary<Type,int> types=new Dictionary<Type,int>();
        public SaveWriter(Stream sink,int bufferSize=1<<16){this.sink=sink;buf=new byte[bufferSize];}
        public void BeginSection(){strings.Clear();types.Clear();}
        public void Flush(){if(pos>0){sink.Write(buf,0,pos);pos=0;}}
        void Ensure(int n){if(pos+n>buf.Length)Flush();}
        public void Byte(int b){if(pos==buf.Length)Flush();buf[pos++]=(byte)b;}
        public void VarUInt(ulong v){Ensure(10);while(v>=0x80){buf[pos++]=(byte)(v|0x80);v>>=7;}buf[pos++]=(byte)v;}
        public void VarInt(long v)=>VarUInt((ulong)((v<<1)^(v>>63)));
        public void Float(float f){Ensure(4);int b=BitConverter.SingleToInt32Bits(f);buf[pos++]=(byte)b;buf[pos++]=(byte)(b>>8);buf[pos++]=(byte)(b>>16);buf[pos++]=(byte)(b>>24);}
        public void Double(double d){Ensure(8);long b=BitConverter.DoubleToInt64Bits(d);for(int i=0;i<8;i++){buf[pos++]=(byte)b;b>>=8;}}
        // 0 = empty or null, 1 = new text (length, bytes), n >= 2 = text number n - 2 of this section.
        public void String(string s)
        {
            if(string.IsNullOrEmpty(s)){Byte(0);return;}
            if(strings.TryGetValue(s,out int i)){VarUInt((ulong)i+2);return;}
            strings[s]=strings.Count;Byte(1);
            int len=Encoding.UTF8.GetByteCount(s);VarUInt((ulong)len);
            if(len<=buf.Length){Ensure(len);Encoding.UTF8.GetBytes(s,0,s.Length,buf,pos);pos+=len;}
            else{Flush();var big=Encoding.UTF8.GetBytes(s);sink.Write(big,0,big.Length);}
        }

        // ---- generic, reflection based (Unity field model) ----
        internal void WriteObject(object o,TypeModel m)
        {
            if(o==null){Byte(0);return;}
            Begin(m);
            var fields=m.fields;for(int i=0;i<fields.Length;i++)Value(fields[i].info.GetValue(o),fields[i].desc);
        }
        // Flag, type number and, the first time a type appears in a section, its schema.
        internal void Begin(TypeModel m)
        {
            Byte(1);
            if(types.TryGetValue(m.type,out int idx)){VarUInt((ulong)idx);return;}
            idx=types.Count;types[m.type]=idx;VarUInt((ulong)idx);
            VarUInt((ulong)m.fields.Length);
            foreach(var f in m.fields){String(f.name);f.desc.Write(this);}
        }
        internal void Value(object v,SaveDesc d)
        {
            switch(d.kind){
                case SaveKind.Bool:Byte(v!=null&&(bool)v?1:0);break;
                case SaveKind.Int:
                    if(v==null)VarInt(0);
                    else switch(d.code){case TypeCode.Int32:VarInt((int)v);break;case TypeCode.UInt32:VarInt((uint)v);break;case TypeCode.Byte:VarInt((byte)v);break;case TypeCode.Int16:VarInt((short)v);break;default:VarInt(Convert.ToInt64(v));break;}
                    break;
                case SaveKind.Long:if(v==null)VarInt(0);else if(d.code==TypeCode.Int64)VarInt((long)v);else VarInt(unchecked((long)(ulong)v));break;
                case SaveKind.Float:Float(v==null?0f:(float)v);break;
                case SaveKind.Double:Double(v==null?0d:(double)v);break;
                case SaveKind.String:String((string)v);break;
                case SaveKind.Enum:VarInt(v==null?0:Convert.ToInt64(v));break;
                case SaveKind.Object:WriteObject(v,d.Model);break;
                default:Sequence(v,d);break;
            }
        }
        void Sequence(object v,SaveDesc d)
        {
            if(v==null){Byte(0);return;}
            if(v is string[] sa){VarUInt((ulong)sa.Length);foreach(var s in sa)String(s);return;}
            if(v is List<string> ls){VarUInt((ulong)ls.Count);for(int i=0;i<ls.Count;i++)String(ls[i]);return;}
            if(v is float[] fa){VarUInt((ulong)fa.Length);foreach(var f in fa)Float(f);return;}
            if(v is int[] ia){VarUInt((ulong)ia.Length);foreach(var n in ia)VarInt(n);return;}
            var l=(IList)v;VarUInt((ulong)l.Count);for(int i=0;i<l.Count;i++)Value(l[i],d.elem);
        }

        // ---- fast path for the changed players: same bytes as WriteObject, without boxing every field ----
        static readonly string[] PlayerFieldOrder={"id","name","team","position","nationality","preferredFoot","photo","source","assessment","salarySource","valueSource","rosterSource","rosterAsOf","surname","givenNames","birthDate","evidence","positions","positionLevels","age","number","unavailableDays","heightCm","weightKg","physiqueSource","tmId","contractUntil","caps","capGoals","injuryProneness","development","performanceModifier","rating","potential","fitness","morale","value","wage","attributes"};
        internal static readonly bool FastPlayers=Matches(typeof(PlayerData),PlayerFieldOrder)&&Matches(typeof(AttributeValue),new[]{"key","value"});
        static bool Matches(Type t,string[] names){var f=TypeModel.Of(t).fields;if(f.Length!=names.Length)return false;for(int i=0;i<f.Length;i++)if(f[i].name!=names[i])return false;return true;}
        // The attributes are given apart from the player (see CareerSaveSnapshot): keys, then values from start.
        internal void Player(PlayerData p,string[] keys,float[] values,int start)
        {
            var model=TypeModel.Of(typeof(PlayerData));
            if(!FastPlayers){var full=p.Copy();full.attributes=keys==null?null:Enumerable.Range(0,keys.Length).Select(i=>new AttributeValue{key=keys[i],value=values[start+i]}).ToArray();WriteObject(full,model);return;}
            Begin(model);
            String(p.id);String(p.name);String(p.team);String(p.position);String(p.nationality);String(p.preferredFoot);String(p.photo);String(p.source);String(p.assessment);String(p.salarySource);String(p.valueSource);String(p.rosterSource);String(p.rosterAsOf);
            String(p.surname);String(p.givenNames);String(p.birthDate);
            if(p.evidence==null)Byte(0);else{Begin(TypeModel.Of(typeof(PlayerIdentityEvidence)));String(p.evidence.birthDate);}
            var pos=p.positions;if(pos==null)Byte(0);else{VarUInt((ulong)pos.Length);for(int i=0;i<pos.Length;i++)String(pos[i]);}
            String(p.positionLevels);VarInt(p.age);VarInt(p.number);VarInt(p.unavailableDays);VarInt(p.heightCm);VarInt(p.weightKg);String(p.physiqueSource);String(p.tmId);String(p.contractUntil);VarInt(p.caps);VarInt(p.capGoals);
            Float(p.injuryProneness);Float(p.development);Float(p.performanceModifier);Float(p.rating);Float(p.potential);Float(p.fitness);Float(p.morale);VarInt(p.value);VarInt(p.wage);
            if(keys==null)Byte(0);
            else{
                VarUInt((ulong)keys.Length);var attr=TypeModel.Of(typeof(AttributeValue));
                for(int i=0;i<keys.Length;i++){Begin(attr);String(keys[i]);Float(values[start+i]);}
            }
        }
    }

    public sealed class SaveReader
    {
        sealed class Remote { public string[] names;public SaveDesc[] descs;public TypeModel mappedFor;public int[] map; }
        readonly Stream src;readonly byte[] buf=new byte[1<<16];int pos,len;
        readonly List<string> strings=new List<string>();readonly List<Remote> types=new List<Remote>();
        public SaveReader(Stream src){this.src=src;}
        public void BeginSection(){strings.Clear();types.Clear();}
        void Need(int n)
        {
            if(len-pos>=n)return;
            if(pos>0){Buffer.BlockCopy(buf,pos,buf,0,len-pos);len-=pos;pos=0;}
            while(len<n){int r=src.Read(buf,len,buf.Length-len);if(r<=0)throw new EndOfStreamException("Sauvegarde tronquée.");len+=r;}
        }
        public int Byte(){if(pos==len)Need(1);return buf[pos++];}
        public ulong VarUInt(){ulong v=0;int shift=0;while(true){int b=Byte();v|=(ulong)(b&0x7F)<<shift;if(b<0x80)return v;shift+=7;if(shift>63)throw new InvalidDataException("Entier invalide.");}}
        public long VarInt(){ulong u=VarUInt();return (long)(u>>1)^-(long)(u&1);}
        public float Float(){Need(4);int b=buf[pos]|buf[pos+1]<<8|buf[pos+2]<<16|buf[pos+3]<<24;pos+=4;return BitConverter.Int32BitsToSingle(b);}
        public double Double(){Need(8);long b=0;for(int i=7;i>=0;i--)b=b<<8|buf[pos+i];pos+=8;return BitConverter.Int64BitsToDouble(b);}
        public string String()
        {
            ulong v=VarUInt();
            if(v==0)return "";
            if(v>=2){int i=(int)(v-2);if(i>=strings.Count)throw new InvalidDataException("Texte inconnu.");return strings[i];}
            int n=(int)VarUInt();string s;
            if(n<=buf.Length){Need(n);s=Encoding.UTF8.GetString(buf,pos,n);pos+=n;}
            else{var big=new byte[n];int have=Math.Min(len-pos,n);Buffer.BlockCopy(buf,pos,big,0,have);pos+=have;while(have<n){int r=src.Read(big,have,n-have);if(r<=0)throw new EndOfStreamException("Sauvegarde tronquée.");have+=r;}s=Encoding.UTF8.GetString(big);}
            strings.Add(s);return s;
        }
        static object New(Type t){try{return Activator.CreateInstance(t,true);}catch(MissingMethodException){return System.Runtime.Serialization.FormatterServices.GetUninitializedObject(t);}}
        static object ConvertInt(long l,Type t)
        {
            switch(Type.GetTypeCode(t)){
                case TypeCode.Byte:return (byte)l;case TypeCode.SByte:return (sbyte)l;case TypeCode.Int16:return (short)l;case TypeCode.UInt16:return (ushort)l;
                case TypeCode.UInt32:return (uint)l;case TypeCode.Char:return (char)l;case TypeCode.UInt64:return (ulong)l;case TypeCode.Int64:return l;default:return (int)l;
            }
        }
        Remote ReadSchema()
        {
            int n=(int)VarUInt();var r=new Remote{names=new string[n],descs=new SaveDesc[n]};
            for(int i=0;i<n;i++){r.names[i]=String();r.descs[i]=SaveDesc.Read(this);}
            return r;
        }
        // Local object of type d.type, filled from the next object in the stream.
        internal object ReadObject(SaveDesc d)
        {
            if(Byte()==0)return New(d.type);
            int idx=(int)VarUInt();Remote rt;
            if(idx==types.Count){rt=ReadSchema();types.Add(rt);}else if(idx<types.Count)rt=types[idx];else throw new InvalidDataException("Type inconnu.");
            var m=d.Model;
            if(rt.mappedFor!=m){
                rt.map=new int[rt.names.Length];
                for(int i=0;i<rt.map.Length;i++){rt.map[i]=m.index.TryGetValue(rt.names[i],out int li)&&m.fields[li].desc.Same(rt.descs[i])?li:-1;}
                rt.mappedFor=m;
            }
            var o=New(m.type);
            for(int i=0;i<rt.map.Length;i++){
                if(rt.map[i]<0){Skip(rt.descs[i]);continue;}
                var f=m.fields[rt.map[i]];f.info.SetValue(o,Value(f.desc));
            }
            return o;
        }
        object Value(SaveDesc d)
        {
            switch(d.kind){
                case SaveKind.Bool:return Byte()!=0;
                case SaveKind.Int:case SaveKind.Long:return ConvertInt(VarInt(),d.type);
                case SaveKind.Float:return Float();
                case SaveKind.Double:return Double();
                case SaveKind.String:return String();
                case SaveKind.Enum:return Enum.ToObject(d.type,VarInt());
                case SaveKind.Object:return ReadObject(d);
                default:return Sequence(d);
            }
        }
        object Sequence(SaveDesc d)
        {
            int n=(int)VarUInt();var t=d.type;
            if(t==typeof(string[])){var a=new string[n];for(int i=0;i<n;i++)a[i]=String();return a;}
            if(t==typeof(List<string>)){var l=new List<string>(n);for(int i=0;i<n;i++)l.Add(String());return l;}
            if(t==typeof(float[])){var a=new float[n];for(int i=0;i<n;i++)a[i]=Float();return a;}
            if(t==typeof(int[])){var a=new int[n];for(int i=0;i<n;i++)a[i]=(int)VarInt();return a;}
            if(d.kind==SaveKind.Array){var a=Array.CreateInstance(t.GetElementType(),n);for(int i=0;i<n;i++)a.SetValue(Value(d.elem),i);return a;}
            var list=(IList)Activator.CreateInstance(t,n);for(int i=0;i<n;i++)list.Add(Value(d.elem));return list;
        }
        void Skip(SaveDesc r)
        {
            switch(r.kind){
                case SaveKind.Bool:Byte();break;
                case SaveKind.Int:case SaveKind.Long:case SaveKind.Enum:VarInt();break;
                case SaveKind.Float:Need(4);pos+=4;break;
                case SaveKind.Double:Need(8);pos+=8;break;
                case SaveKind.String:String();break;
                case SaveKind.Object:
                    if(Byte()==0)break;
                    int idx=(int)VarUInt();Remote rt;
                    if(idx==types.Count){rt=ReadSchema();types.Add(rt);}else rt=types[idx];
                    foreach(var f in rt.descs)Skip(f);
                    break;
                default:{int n=(int)VarUInt();for(int i=0;i<n;i++)Skip(r.elem);break;}
            }
        }
        public Career ReadCareer()=>(Career)ReadObject(SaveDesc.Of(typeof(Career)));
        public List<T> ReadList<T>()where T:class
        {
            int n=(int)VarUInt();var list=new List<T>(n);var d=SaveDesc.Of(typeof(T));
            for(int i=0;i<n;i++)list.Add((T)ReadObject(d));
            return list;
        }
    }

    // Everything a background thread needs to write a save, captured on the main thread without reflection on the bulk of the data:
    // a copy of the career without its big lists, and private copies of those lists. Later changes to the live career cannot
    // reach it, so the file is one consistent state. Encoding and compression then happen on the writing thread.
    public sealed class CareerSaveSnapshot
    {
        internal Career career;
        internal PlayerData[] players;internal int[] attributeStart;internal string[][] attributeKeys;internal float[] attributeValues;
        internal Employment[] contracts;internal Fixture[] fixtures;
        // This season's player statistic lines: copies of the live ones (written as texts by the writer) or, when nothing changed since the last flush, the texts already built.
        internal PlayerStatLine[] statLines;internal List<string> statRows;
        public int PlayerCount=>players?.Length??0;
        public string Breakdown;  // milliseconds per step of the capture, for benchmarks
    }

    // Copies of mutable objects (the object itself, then every array, list and nested object it holds).
    internal static class SaveClone
    {
        static readonly MethodInfo memberwise=typeof(object).GetMethod("MemberwiseClone",BindingFlags.Instance|BindingFlags.NonPublic);
        static readonly Func<object,object> shallow=MakeShallow();
        static Func<object,object> MakeShallow(){try{return (Func<object,object>)Delegate.CreateDelegate(typeof(Func<object,object>),null,memberwise);}catch(Exception){return o=>memberwise.Invoke(o,null);}}
        static readonly Dictionary<Type,FieldInfo[]> refFields=new Dictionary<Type,FieldInfo[]>();
        static FieldInfo[] References(Type t)
        {
            lock(refFields){
                if(refFields.TryGetValue(t,out var f))return f;
                // Saved fields only (TypeModel leaves out the big lists written apart); strings and numbers are copied by the shallow copy.
                return refFields[t]=TypeModel.Of(t).fields.Where(x=>x.desc.kind==SaveKind.List||x.desc.kind==SaveKind.Array||x.desc.kind==SaveKind.Object&&(!x.info.FieldType.IsValueType||References(x.info.FieldType).Length>0)).Select(x=>x.info).ToArray();
            }
        }
        public static T Of<T>(T o)where T:class=>(T)Copy(o);
        public static object Any(object o)=>Copy(o);
        static object Copy(object o)
        {
            if(o==null)return null;
            var t=o.GetType();
            if(!(o is IList)){
                var c=o is ISaveCopy sc?sc.SaveCopy():shallow(o);
                foreach(var f in References(t)){var v=f.GetValue(o);if(v!=null)f.SetValue(c,Copy(v));}
                return c;
            }
            if(o is string[]sa)return sa.Clone();
            if(o is float[]||o is int[])return ((Array)o).Clone();
            if(o is List<string> ls)return new List<string>(ls);
            if(o is Array arr){var copy=(Array)arr.Clone();var et=t.GetElementType();if(!et.IsValueType&&et!=typeof(string))for(int i=0;i<copy.Length;i++)copy.SetValue(Copy(arr.GetValue(i)),i);return copy;}
            var l=(IList)o;var list=(IList)Activator.CreateInstance(t,l.Count);foreach(var x in l)list.Add(x==null||x is string||x.GetType().IsValueType?x:Copy(x));return list;
        }
    }

    // Reads at most `left` bytes of a stream (the compressed payload, without the footer behind it).
    sealed class Bounded:Stream
    {
        readonly Stream inner;long left;
        public Bounded(Stream inner,long left){this.inner=inner;this.left=left;}
        public override int Read(byte[] buffer,int offset,int count){if(left<=0)return 0;int n=inner.Read(buffer,offset,(int)Math.Min(count,left));left-=n;return n;}
        public override bool CanRead=>true;public override bool CanSeek=>false;public override bool CanWrite=>false;
        public override long Length=>throw new NotSupportedException();public override long Position{get=>throw new NotSupportedException();set=>throw new NotSupportedException();}
        public override void Flush(){}public override long Seek(long o,SeekOrigin s)=>throw new NotSupportedException();public override void SetLength(long v)=>throw new NotSupportedException();public override void Write(byte[] b,int o,int c)=>throw new NotSupportedException();
    }

    public static class SaveFile
    {
        static readonly byte[] Magic={(byte)'T',(byte)'L',(byte)'S',(byte)'B'};
        public const int Version=1;
        static readonly byte[] Footer={(byte)'T',(byte)'L',(byte)'E',(byte)'N'};
        const int MaxMeta=1<<20;
        public static bool IsBinary(string path)
        {
            try{using(var fs=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read)){var h=new byte[4];return fs.Read(h,0,4)==4&&h[0]==Magic[0]&&h[1]==Magic[1]&&h[2]==Magic[2]&&h[3]==Magic[3];}}
            catch(IOException){return false;}
        }
        public static void Write(Stream output,string meta,CareerSaveSnapshot snap)
        {
            var metaBytes=Encoding.UTF8.GetBytes(meta??"");
            output.Write(Magic,0,4);output.WriteByte(Version);
            output.Write(BitConverter.GetBytes(metaBytes.Length),0,4);output.Write(metaBytes,0,metaBytes.Length);
            using(var gz=new GZipStream(output,CompressionLevel.Fastest,true)){
                var w=new SaveWriter(gz);
                w.BeginSection();w.Byte(1);w.WriteObject(snap.career,TypeModel.Of(typeof(Career)));
                w.BeginSection();w.Byte(2);int n=snap.players.Length;w.VarUInt((ulong)n);
                for(int i=0;i<n;i++)w.Player(snap.players[i],snap.attributeKeys[i],snap.attributeValues,snap.attributeStart[i]);
                w.BeginSection();w.Byte(3);var cm=TypeModel.Of(typeof(Employment));w.VarUInt((ulong)snap.contracts.Length);foreach(var e in snap.contracts)w.WriteObject(e,cm);
                w.BeginSection();w.Byte(4);var fm=TypeModel.Of(typeof(Fixture));w.VarUInt((ulong)snap.fixtures.Length);foreach(var f in snap.fixtures)w.WriteObject(f,fm);
                w.BeginSection();w.Byte(5);
                var rows=snap.statRows;if(rows==null){rows=new List<string>(snap.statLines.Length);foreach(var l in snap.statLines)rows.Add(AiStatCodec.Write(l));}
                w.VarUInt((ulong)rows.Count);foreach(var r in rows)w.String(r);
                w.Byte(0);w.Flush();
            }
            // Written after the compressed stream: a file cut anywhere (even inside the gzip checksum) lacks it.
            output.Write(Footer,0,4);
        }
        // Names of the fields of a type that the format writes (tests check that none is forgotten).
        public static IEnumerable<string> SavedFields(Type t)=>TypeModel.Of(t).fields.Select(f=>f.name);
        // Fields written as sections of their own (the three big lists, this season's statistic rows) or only used by the former compact JSON.
        public static bool IsWrittenApart(FieldInfo f)=>TypeModel.IsSkipped(f);
        // True while the optimized player writer matches PlayerData's fields (a test fails when a field is added without updating it).
        public static bool FastPlayerPath=>SaveWriter.FastPlayers;
        // One object alone (own tables), for tests and tools: written with its schema, read back into any type with the same field names.
        public static byte[] Encode(object o)
        {
            var ms=new MemoryStream();var w=new SaveWriter(ms);w.BeginSection();w.WriteObject(o,TypeModel.Of(o.GetType()));w.Flush();return ms.ToArray();
        }
        public static T Decode<T>(byte[] data)where T:class=>(T)new SaveReader(new MemoryStream(data)).ReadObject(SaveDesc.Of(typeof(T)));
        // JSON header only (no decompression).
        public static string ReadMeta(Stream input)
        {
            var h=new byte[9];Fill(input,h,9);
            if(h[0]!=Magic[0]||h[1]!=Magic[1]||h[2]!=Magic[2]||h[3]!=Magic[3]||h[4]!=Version)throw new InvalidDataException("Format de sauvegarde inconnu.");
            int n=BitConverter.ToInt32(h,5);if(n<0||n>MaxMeta)throw new InvalidDataException("En-tête invalide.");
            var meta=new byte[n];Fill(input,meta,n);return Encoding.UTF8.GetString(meta);
        }
        static void Fill(Stream s,byte[] b,int n){int have=0;while(have<n){int r=s.Read(b,have,n-have);if(r<=0)throw new EndOfStreamException("Sauvegarde tronquée.");have+=r;}}
        public static Career Read(Stream input,out string meta)
        {
            if(input.CanSeek){long at=input.Position;if(input.Length<at+4)throw new EndOfStreamException("Sauvegarde tronquée.");input.Seek(-4,SeekOrigin.End);var tail=new byte[4];Fill(input,tail,4);input.Seek(at,SeekOrigin.Begin);for(int i=0;i<4;i++)if(tail[i]!=Footer[i])throw new InvalidDataException("Sauvegarde tronquée.");}
            meta=ReadMeta(input);
            Stream payload=input.CanSeek?new Bounded(input,input.Length-4-input.Position):input;
            using(var gz=new GZipStream(payload,CompressionMode.Decompress,true)){
                var r=new SaveReader(gz);Career career=null;List<PlayerData> players=null;List<Employment> contracts=null;List<Fixture> fixtures=null;List<string> statRows=null;
                while(true){
                    int tag=r.Byte();
                    if(tag==0)break;
                    r.BeginSection();
                    switch(tag){
                        case 1:career=r.ReadCareer();break;
                        case 2:players=r.ReadList<PlayerData>();break;
                        case 3:contracts=r.ReadList<Employment>();break;
                        case 4:fixtures=r.ReadList<Fixture>();break;
                        case 5:{int n=(int)r.VarUInt();statRows=new List<string>(n);for(int i=0;i<n;i++)statRows.Add(r.String());break;}
                        default:throw new InvalidDataException("Section inconnue : "+tag);
                    }
                }
                // Read to the end of the compressed stream: a truncated file or a wrong checksum is refused here.
                var rest=new byte[256];while(gz.Read(rest,0,rest.Length)>0){}
                if(career==null)throw new InvalidDataException("Sauvegarde sans carrière.");
                if(career.world!=null){career.world.rosterChanges=players??new List<PlayerData>();career.world.contracts=contracts??new List<Employment>();career.world.fixtures=fixtures??new List<Fixture>();if(statRows!=null){career.world.aiDepth??=new AiDepthState();career.world.aiDepth.statRows=statRows;}}
                return career;
            }
        }
    }

    public partial class Career
    {
        // Main thread, a few milliseconds: see CareerSaveSnapshot. The snapshot is then written from any thread (SaveFile.Write).
        public CareerSaveSnapshot CaptureSaveSnapshot()
        {
            var sw=System.Diagnostics.Stopwatch.StartNew();long t0=0;string Lap(){long t=sw.ElapsedTicks;string r=((t-t0)*1000.0/System.Diagnostics.Stopwatch.Frequency).ToString("0.0",System.Globalization.CultureInfo.InvariantCulture);t0=t;return r;}
            var s=new CareerSaveSnapshot();
            s.career=(Career)SaveClone.Of(this);string core=Lap();
            var roster=world?.rosterChanges;int n=roster?.Count??0;
            s.players=new PlayerData[n];s.attributeStart=new int[n];s.attributeKeys=new string[n][];
            int total=0;for(int i=0;i<n;i++)total+=roster[i]?.attributes?.Length??0;
            s.attributeValues=new float[total];int at=0;string[] last=null;
            for(int i=0;i<n;i++){
                var p=roster[i]??new PlayerData();s.players[i]=p.CopyWithoutAttributes();s.attributeStart[i]=at;
                var attrs=p.attributes;if(attrs==null){s.attributeKeys[i]=null;continue;}
                // Players nearly all share one key list: keep one array for them (checked key by key, never assumed).
                bool same=last!=null&&last.Length==attrs.Length;
                for(int k=0;k<attrs.Length;k++){var a=attrs[k];if(a==null){s.attributeValues[at++]=0;same=same&&last[k]=="";continue;}s.attributeValues[at++]=a.value;if(same&&!string.Equals(last[k],a.key??"",StringComparison.Ordinal))same=false;}
                if(!same){last=new string[attrs.Length];for(int k=0;k<attrs.Length;k++)last[k]=attrs[k]?.key??"";}
                s.attributeKeys[i]=last;
            }
            string pl=Lap();
            var c=world?.contracts;s.contracts=new Employment[c?.Count??0];for(int i=0;i<s.contracts.Length;i++)s.contracts[i]=c[i]==null?new Employment():(Employment)c[i].SaveCopy();
            var f=world?.fixtures;s.fixtures=new Fixture[f?.Count??0];for(int i=0;i<s.fixtures.Length;i++)s.fixtures[i]=f[i]==null?new Fixture():(Fixture)f[i].SaveCopy();
            string co=Lap();
            // The live statistic lines are copied (their texts are built by the writer); FlushAiStats would build them here, on the main thread.
            if(world!=null&&aiLive!=null&&aiLiveDirty){s.statLines=aiLive.Values.Select(l=>(PlayerStatLine)l.SaveCopy()).ToArray();if(s.career.world?.aiDepth!=null)s.career.world.aiDepth.statSeason=world.year;}
            else s.statRows=new List<string>(world?.aiDepth?.statRows??new List<string>());
            s.Breakdown="carrière "+core+" | joueurs "+pl+" | contrats+matchs "+co+" | stats "+Lap();
            return s;
        }
    }
}
