using System;
using System.IO;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Text;
using System.Linq;
using System.Reflection;

namespace ScanLabCommunity {
public sealed class Item {
    public string Name, Variant, Bits;
    public string[] Keys;
    public int Length;
    public int Value {get {return Convert.ToInt32(Bits,2);}}
    public string[] Cells(){return new[]{Name,Variant,String.Join(",",Keys),Length.ToString(),Bits};}
}
public sealed class Catalog {
    public const string Header="Model\tVariant\tPrefixes\tLength\tBinary";
    public readonly List<Item> Items=new List<Item>();
    public static string Example(){
        using(var s=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("demo.tsv")))
            return s.ReadToEnd();
    }
    static void Require(bool ok,int n,string why){
        if(!ok)throw new InvalidDataException("第 "+n+" 行  ·  "+why);
    }
    public static Catalog Read(string text){
        var cat=new Catalog();
        using(var input=new StringReader(text)){
            Require(input.ReadLine()==Header,1,"请使用示例表头和制表符分隔的 UTF-8 文件。");
            string line; int n=1;
            while((line=input.ReadLine())!=null){
                n++;
                if(String.IsNullOrWhiteSpace(line))continue;
                var a=line.Split('\t').Select(x=>x.Trim()).ToArray();
                Require(a.Length==5,n,"每行应有五列。");
                var t=new Item{Name=a[0].ToUpperInvariant(),Variant=a[1],Keys=a[2].ToUpperInvariant().Split(',').Select(x=>x.Trim()).OrderBy(x=>x,StringComparer.Ordinal).ToArray(),Bits=a[4]};
                Require(Regex.IsMatch(t.Name,@"^[A-Z0-9][A-Z0-9._-]{0,31}$")&&Regex.IsMatch(t.Variant,@"^[\p{L}0-9][\p{L}0-9 ._-]{0,23}$"),n,"请检查机型和版本名。");
                Require(Int32.TryParse(a[3],out t.Length)&&t.Length>=2&&t.Length<=64,n,"SN 总长度应为 2 至 64。");
                Require(t.Keys.Distinct().Count()==t.Keys.Length&&t.Keys.All(k=>Regex.IsMatch(k,"^[A-Z0-9]+$")&&k.Length<t.Length),n,"前缀需为字母数字、短于 SN，且不能重复。");
                Require(Regex.IsMatch(t.Bits,"^[01]{16}$"),n,"编码应为 16 位 0 或 1。");
                foreach(var old in cat.Items){
                    Require(old.Bits!=t.Bits,n,"编码已用于 "+old.Name+" / "+old.Variant);
                    if(t.Name==old.Name){
                        Require(!String.Equals(old.Variant,t.Variant,StringComparison.OrdinalIgnoreCase),n,"同机型版本重复。");
                        Require(old.Length==t.Length&&old.Keys.SequenceEqual(t.Keys),n,"同一机型各版本的前缀和长度须一致。");
                    }else{
                        foreach(var k in t.Keys)foreach(var b in old.Keys)
                            Require(!k.StartsWith(b,StringComparison.Ordinal)&&!b.StartsWith(k,StringComparison.Ordinal),n,"前缀与 "+old.Name+" 重叠。");
                    }
                }
                cat.Items.Add(t);
            }
        }
        Require(cat.Items.Count>0,2,"至少需要一条记录。");
        return cat;
    }
    public List<Item> Find(string query,bool reverse){
        string q=query.Trim().ToUpperInvariant();
        if(reverse)return Items.Where(t=>t.Bits==q).ToList();
        if(!Regex.IsMatch(q,@"^[A-Z0-9._-]+$"))return new List<Item>();
        bool serial=Regex.IsMatch(q,"^[A-Z0-9]+$");
        var found=Items.Where(t=>q==t.Name||t.Keys.Contains(q)||
            (serial&&q.Length==t.Length&&t.Keys.Any(k=>q.StartsWith(k,StringComparison.Ordinal)))).ToList();
        if(found.Select(t=>t.Name).Distinct().Count()>1)throw new InvalidDataException("输入同时匹配多个机型，请检查机型名与前缀。");
        return found;
    }
    public string Serialize(){
        return Header+"\r\n"+String.Join("\r\n",Items.Select(t=>String.Join("\t",t.Cells())))+"\r\n";
    }
}
public static class LocalFile {
    public static string PathName=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"catalog.tsv");
    public static string Snapshot;
    public static string Read(){
        try{return File.ReadAllText(PathName,new UTF8Encoding(false,true));}
        catch(FileNotFoundException){return null;}
    }
    public static void Save(Catalog cat){
        using(var handle=new FileStream(PathName+".lock",FileMode.OpenOrCreate,FileAccess.Write,FileShare.None,1,FileOptions.DeleteOnClose)){
            if(Read()!=Snapshot)throw new IOException("配置已在其他窗口更改，请重启后再操作。");
            string tmp=PathName+"."+Guid.NewGuid().ToString("N")+".tmp";
            string content=cat.Serialize();
            try{
                File.WriteAllText(tmp,content,new UTF8Encoding(true));
                if(Snapshot==null)File.Move(tmp,PathName);
                else File.Replace(tmp,PathName,PathName+".bak");
                Snapshot=content;
            }finally{if(File.Exists(tmp))File.Delete(tmp);}
        }
    }
}
}
