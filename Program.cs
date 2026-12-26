using System;
using System.IO;
using System.Windows.Forms;
namespace ScanLabCommunity {
static class Program {
    static void Check(){
        string raw=Catalog.Example();
        Catalog c=Catalog.Read(raw);
        if(c.Find("LX0112345678",false).Count!=2||c.Find("LX011234567",false).Count!=0||c.Find("ob7",false).Count!=1||c.Find("LUMEN",false).Count!=2)throw new Exception("lookup");
        foreach(var bad in new[]{raw.Replace("OB7","LX0"),raw.Replace("Amber","Mint"),raw.Replace("0010010001101000","0001001000110100"),raw.Replace("OB7","OB7,OB7"),raw.Replace("0010010001101000","XYZ")}){
            try{Catalog.Read(bad);throw new Exception("conflict accepted");}catch(InvalidDataException){}
        }
        for(int i=0;i<65536;i++){
            string runs=Bars.Pattern(Convert.ToString(i,2).PadLeft(16,'0'));
            int total=0;foreach(char ch in runs)total+=ch-'0';
            if(total!=123||runs.Length!=67)throw new Exception("barcode");
        }
        Lookup.VerifyUI(c);Editor.Verify(c);
        string path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".tsv");
        LocalFile.PathName=path;
        try{
            LocalFile.Save(c);LocalFile.Save(Catalog.Read(raw.Replace("ORBIT","GLOW")));
            if(Catalog.Read(File.ReadAllText(path+".bak")).Serialize()!=c.Serialize())throw new Exception("backup");
            File.AppendAllText(path," ");
            try{LocalFile.Save(c);throw new Exception("stale file");}catch(IOException){}
        }finally{File.Delete(path);File.Delete(path+".bak");}
    }
    [STAThread] static int Main(string[] args){
        Application.EnableVisualStyles();
        if(args.Length==1&&args[0]=="--test"){
            try{Check();return 0;}catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
        try{
            LocalFile.Snapshot=LocalFile.Read();
            Application.Run(new Lookup(Catalog.Read(LocalFile.Snapshot??Catalog.Example())));
            return 0;
        }catch(Exception e){MessageBox.Show("无法启动。请检查程序目录中的 catalog.tsv 和备份。\n"+e.Message,"ScanLab Community");return 1;}
    }
}
}
