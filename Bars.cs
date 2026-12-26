using System;
using System.Drawing;
using System.Text.RegularExpressions;
namespace ScanLabCommunity {
public static class Bars {
    // Code 128, code set C. Widths for symbols 0 through 102.
    static readonly string[] Symbols=("212222 222122 222221 121223 121322 131222 122213 122312 132212 221213 221312 231212 112232 122132 122231 113222 123122 123221 223211 221132 221231 213212 223112 312131 311222 321122 321221 312212 322112 322211 212123 212321 232121 111323 131123 131321 112313 132113 132311 211313 231113 231311 112133 112331 132131 113123 113321 133121 313121 211331 231131 213113 213311 213131 311123 311321 331121 312113 312311 332111 314111 221411 431111 111224 111422 121124 121421 141122 141221 112214 112412 122114 122411 142112 142211 241211 221114 413111 241112 134111 111242 121142 121241 114212 124112 124211 411212 421112 421211 212141 214121 412121 111143 111341 131141 114113 114311 411113 411311 113141 114131 311141 411131").Split(' ');
    public static string Pattern(string bits){
        if(!Regex.IsMatch(bits,@"\A[01]{16}\z"))throw new ArgumentException();
        int check=105;
        string pattern="211232";
        for(int pos=0;pos<8;pos++){
            int symbol=Int32.Parse(bits.Substring(pos*2,2));
            check+=(pos+1)*symbol;
            pattern+=Symbols[symbol];
        }
        return pattern+Symbols[check%103]+"2331112";
    }
    public static void Paint(Graphics g,Rectangle box,string bits){
        int scale=box.Width/147;
        if(scale<1)return;
        int left=(box.Width-123*scale)/2;
        bool black=true;
        foreach(char c in Pattern(bits)){
            int width=scale*(c-'0');
            if(black)g.FillRectangle(Brushes.Black,left,5,width,box.Height-10);
            left+=width;black=!black;
        }
    }
}
}
