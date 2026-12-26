using System;
using System.Drawing;
using System.Windows.Forms;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Reflection;
[assembly:AssemblyTitle("ScanLab Community")]
[assembly:AssemblyDescription("作者：苓依")]
[assembly:AssemblyMetadata("Author","苓依")]
[assembly:AssemblyVersion("0.1.0.0")]
namespace ScanLabCommunity {
public class Desk:Form {
    protected static Color navy=Color.FromArgb(19,43,68),green=Color.FromArgb(0,110,98);
    public Desk(string title,int width,int height){
        Text=title;Font=new Font("Microsoft YaHei UI",10);AutoScaleMode=AutoScaleMode.Dpi;
        AutoScaleDimensions=new SizeF(96,96);ClientSize=new Size(width,height);
        BackColor=Color.FromArgb(242,247,250);ForeColor=navy;
        FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
    }
    protected T Put<T>(T c,int x,int y,int w,int h) where T:Control{
        c.SetBounds(x,y,w,h);Controls.Add(c);return c;
    }
    protected Label Caption(string s,int x,int y,int w,int h,float size=10,bool bold=false){
        return Put(new Label{Text=s,TextAlign=ContentAlignment.MiddleLeft,Font=new Font(Font.FontFamily,size,bold?FontStyle.Bold:FontStyle.Regular)},x,y,w,h);
    }
    protected Button Btn(string text,int x,int y,int w,Action click,bool accent=false){
        var b=Put(new Button{Text=text,BackColor=accent?green:navy,ForeColor=Color.White,FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand},x,y,w,36);
        b.FlatAppearance.BorderSize=0;b.Click+=delegate{click();};return b;
    }
}
public class Lookup:Desk {
    Catalog data;
    readonly TextBox input;
    readonly ComboBox mode,versions;
    readonly Label summary,model,status,number,hex,bits;
    readonly Button copyNumber,copyBits;
    readonly Panel bars;
    Item result;
    List<Item> options=new List<Item>();
    public Lookup(Catalog cat):base("ScanLab Community  /  0.1    ·    作者：苓依",732,562){
        data=cat;
        Caption("ScanLab",26,14,148,42,21,true);
        Caption("COMMUNITY   /   0.1",177,20,230,34,10,true).ForeColor=green;
        Btn("管理码表",574,18,130,Manage);
        summary=Caption("",28,60,680,35);
        mode=Put(new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList},28,117,163,34);
        mode.Items.AddRange(new object[]{"SN / 前缀 / 机型","二进制反查"});mode.SelectedIndex=0;
        input=Put(new TextBox{Font=new Font("Consolas",16)},203,113,290,36);
        Btn("查询",505,111,96,Search,true);Btn("清空",610,111,94,Clear);
        model=Caption("等待查询",28,163,362,44,15,true);
        Caption("版本",393,167,55,36);
        versions=Put(new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList},449,172,255,34);
        status=Caption("",28,210,681,34,10,true);status.ForeColor=green;
        Caption("十进制    UINT16",28,259,200,26);
        Caption("十六进制    HEX",252,259,180,26);
        number=Caption("",26,284,210,50,23,true);hex=Caption("",251,284,190,50,23,true);
        copyNumber=Btn("复制十进制",551,286,153,CopyDecimal);
        bars=Put(new Panel{BackColor=Color.White},28,350,507,87);
        bars.Paint+=(o,e)=>{if(result!=null)Bars.Paint(e.Graphics,bars.ClientRectangle,result.Bits);};
        bits=Caption("",28,437,507,37,14,true);bits.BackColor=Color.White;bits.TextAlign=ContentAlignment.MiddleCenter;
        copyBits=Btn("复制二进制",551,393,153,CopyBinary);
        Caption("本地离线查询    /    Enter 查询    ·    Esc 清空    ·    换码后请重新复制",28,500,686,38);
        mode.SelectedIndexChanged+=delegate{Clear();};
        input.TextChanged+=delegate{ResetResult();};
        input.PreviewKeyDown+=(o,e)=>{if(e.KeyCode==Keys.Tab&&!e.Shift)e.IsInputKey=true;};
        input.KeyDown+=(o,e)=>{if(e.KeyCode==Keys.Enter||(e.KeyCode==Keys.Tab&&!e.Shift)){e.SuppressKeyPress=true;Search();}};
        versions.SelectedIndexChanged+=delegate{SelectVersion();};
        KeyPreview=true;KeyDown+=(o,e)=>{if(e.KeyCode==Keys.Escape){e.SuppressKeyPress=true;Clear();}};
        Shown+=delegate{input.Focus();};Clear();
    }
    void Clear(){input.Clear();ResetResult();input.Focus();}
    void ResetResult(){
        result=null;versions.Items.Clear();options.Clear();versions.Enabled=false;
        copyBits.Enabled=copyNumber.Enabled=false;number.Text=hex.Text="—";bits.Text="未生成条码";bars.Invalidate();
        model.Text="等待查询";
        bool demo=LocalFile.Snapshot==null;
        summary.Text=(demo?"演示数据  ·  仅供试用":"本机码表")+"    /    "+data.Items.Select(t=>t.Name).Distinct().Count()+" 种机型    ·    "+data.Items.Count+" 条编码";
        status.Text=mode.SelectedIndex==1?"输入完整的 16 位二进制码。":demo?"试试 LX01、LX02 或 ORBIT。可在管理码表中查看全部示例。":"请输入完整 SN、已录入的前缀或机型名。";
    }
    void Search(){
        ResetResult();
        try{
            options=data.Find(input.Text,mode.SelectedIndex==1);
            if(options.Count==0){status.Text="没有匹配项，请检查查询方式、长度和码表。";return;}
            model.Text=options[0].Name;
            foreach(var item in options)versions.Items.Add(item.Variant);
            versions.Enabled=options.Count>1;
            if(options.Count==1)versions.SelectedIndex=0;
            else status.Text="该机型包含多个版本，请核对实物后选择版本。";
        }catch(InvalidDataException e){status.Text=e.Message;}
        finally{input.Focus();input.SelectAll();}
    }
    void SelectVersion(){
        int i=versions.SelectedIndex;
        if(i<0||i>=options.Count)return;
        result=options[i];number.Text=result.Value.ToString();hex.Text="0x"+result.Value.ToString("X4");
        bits.Text=result.Bits;copyBits.Enabled=copyNumber.Enabled=true;bars.Invalidate();
        status.Text="已匹配  ·  "+result.Name+" / "+result.Variant+"    请核对版本后使用";
        input.Focus();input.SelectAll();
    }
    void CopyDecimal(){if(result!=null)Copy(result.Value.ToString());}
    void CopyBinary(){if(result!=null)Copy(result.Bits);}
    void Copy(string value){
        try{Clipboard.SetText(value);status.Text="已复制  ·  "+value;}
        catch(System.Runtime.InteropServices.ExternalException){status.Text="复制失败，请重试。";}
        input.Focus();input.SelectAll();
    }
    void Manage(){
        Clear();
        using(var editor=new Editor(data)){if(editor.ShowDialog(this)==DialogResult.OK)data=editor.Saved;}
        Clear();
    }
    public static void VerifyUI(Catalog c){
        using(var f=new Lookup(c)){
            f.input.Text="LX02";f.Search();
            if(f.copyBits.Enabled||f.versions.Items.Count!=2)throw new Exception("version gate");
            f.versions.SelectedIndex=0;
            if(f.number.Text!="4660"||!f.copyNumber.Enabled)throw new Exception("selection");
            f.input.Text="LX01";if(f.result!=null||f.copyNumber.Enabled)throw new Exception("reset");
            f.Search();f.versions.SelectedIndex=1;
            if(f.hex.Text!="0x5678")throw new Exception("variant");
            f.Search();if(f.result!=null)throw new Exception("rescan");
            f.mode.SelectedIndex=1;f.input.Text=c.Items[2].Bits;f.Search();
            if(f.model.Text!="ORBIT"||f.bits.Text!=c.Items[2].Bits)throw new Exception("reverse");
        }
    }
}
public class Editor:Desk {
    readonly DataGridView grid;
    public Catalog Saved;
    public Editor(Catalog data):base("管理码表  /  ScanLab Community",856,545){
        Caption("本机码表",24,13,220,42,16,true);
        Btn("载入示例",424,18,125,()=>LoadRows(Catalog.Read(Catalog.Example())));
        Btn("导入 TSV",561,18,126,Import);
        Btn("导出 TSV",699,18,131,Export);
        Caption("每个版本一行。多个前缀用英文逗号隔开，同一机型的各版本须填写相同的前缀和 SN 总长度。",24,63,810,35);
        grid=Put(new DataGridView{AllowUserToAddRows=true,AllowUserToDeleteRows=true,RowHeadersWidth=32,BackgroundColor=Color.White,BorderStyle=BorderStyle.None,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill},24,110,806,306);
        grid.RowTemplate.Height=30;
        string[] names={"机型","版本","前缀","SN 总长度","16 位二进制码"};
        int[] weights={16,16,23,16,29};
        for(int i=0;i<5;i++)grid.Columns.Add(new DataGridViewTextBoxColumn{HeaderText=names[i],FillWeight=weights[i],SortMode=DataGridViewColumnSortMode.NotSortable});
        Caption("双击单元格修改，末行新增。选中整行按 Delete 删除。导入只替换预览，保存后才生效。",24,424,808,37);
        Btn("取消",541,480,115,()=>Close());Btn("校验并保存",668,480,162,Commit,true);
        LoadRows(data);
    }
    void LoadRows(Catalog data){
        grid.Rows.Clear();foreach(var t in data.Items)grid.Rows.Add(t.Cells());
    }
    Catalog ValidateGrid(){
        grid.EndEdit();
        var a=new List<string>{Catalog.Header};
        foreach(DataGridViewRow r in grid.Rows)if(!r.IsNewRow){
            string[] fields=r.Cells.Cast<DataGridViewCell>().Select(c=>Convert.ToString(c.Value)).ToArray();
            if(fields.Any(x=>x.IndexOfAny(new[]{'\r','\n','\t'})>=0))throw new InvalidDataException("单元格内不能包含换行或制表符。");
            a.Add(String.Join("\t",fields));
        }
        return Catalog.Read(String.Join("\n",a));
    }
    void Import(){
        using(var d=new OpenFileDialog{Filter="TSV 码表|*.tsv"}){
            if(d.ShowDialog()!=DialogResult.OK)return;
            try{LoadRows(Catalog.Read(File.ReadAllText(d.FileName,new UTF8Encoding(false,true))));}
            catch(Exception e){MessageBox.Show(this,e.Message);}
        }
    }
    void Export(){
        try{
            string text=ValidateGrid().Serialize();
            using(var d=new SaveFileDialog{Filter="TSV 码表|*.tsv",FileName="export.tsv"}){
                if(d.ShowDialog()!=DialogResult.OK)return;
                if(d.FileName.StartsWith(LocalFile.PathName,StringComparison.OrdinalIgnoreCase))throw new IOException("请另选文件名。");
                File.WriteAllText(d.FileName,text,new UTF8Encoding(true));
            }
        }catch(Exception e){MessageBox.Show(this,e.Message);}
    }
    void Commit(){
        try{
            var cat=ValidateGrid();
            if(MessageBox.Show(this,"确认用当前 "+cat.Items.Count+" 行替换本机码表？","保存确认",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
            LocalFile.Save(cat);Saved=cat;DialogResult=DialogResult.OK;
        }catch(Exception e){MessageBox.Show(this,e.Message,"未保存");}
    }
    public static void Verify(Catalog c){
        using(var e=new Editor(c)){if(e.ValidateGrid().Serialize()!=c.Serialize())throw new Exception("table");}
    }
}
}
