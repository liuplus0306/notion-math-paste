using System;
using System.Text.RegularExpressions;
using System.Text;
using System.Collections.Generic;
using System.Linq;

internal class Part {
    public List<string[]> Marks=new List<string[]>();
    public string Value;
    public bool Math;
    public Part(string v,bool m=false){Value=v;Math=m;}
}
internal class Block {
    public string Kind="text",Language="Plain Text";
    public List<Block> Children=new List<Block>();
    public List<Block> Cells=new List<Block>();
    public bool Header;
    public bool Display;
    public List<Part> Parts=new List<Part>();
    public int Length {get {return Parts.Sum(p=>p.Math?1:p.Value.Length);}}
    public string Plain {get {return Display?"$$\n"+Parts[0].Value+"\n$$":String.Concat(Parts.Select(p=>p.Math?"$"+p.Value+"$":p.Value));}}
}
internal class Plan : List<Block> {
    public int Inlines {get {return this.Sum(b=>b.Parts.Count(p=>p.Math));}}
    public int Displays {get {return this.Count(b=>b.Display);}}
    public string Plain {get {return String.Join("\n\n",this.Select(b=>b.Plain));}}
    public string Summary {get {return String.Format("{0} 段，行内公式 {1}，行间公式 {2}",Count,Inlines,Displays);}}
}
internal static class MathParser {
    static int Slashes(string s,int at) {
        int i=at;
        while(i>0 && s[i-1]=='\\')--i;
        return at-i;
    }
    static bool At(string s,int i,string token) {
        return i>=0 && i+token.Length<=s.Length && String.CompareOrdinal(s,i,token,0,token.Length)==0;
    }
    static string Clean(string raw,bool doubled,bool fromTex) {
        string v=raw.Trim();
        if(doubled && !Regex.IsMatch(v,@"(?<!\\)\\(?!\\)"))v=v.Replace(@"\\",@"\");
        // Literal underscores are meaningful in text mode. Never strip every backslash.
        if(!fromTex && !Regex.IsMatch(v,@"\\(?:text\w*|operatorname|mathrm|url|verb)\b"))
            v=Regex.Replace(v,@"(?<=[a-zA-Z0-9)}\]])\\_(?=\{|[0-9]|[a-zA-Z](?![a-zA-Z]))","_");
        if(v.Length==0 || v.Length>8000)throw new FormatException("公式为空或过长");
        if(Regex.IsMatch(v,@"\\(?:href|url|html\w*|includegraphics|def|gdef|newcommand|require)\b"))
            throw new FormatException("公式含链接、外部资源或宏定义");
        int braces=0;
        for(int i=0;i<v.Length;i++) {
            if(v[i]!='{' && v[i]!='}')continue;
            if(Slashes(v,i)%2!=0)continue;
            braces+=(v[i]=='{'?1:-1);
            if(braces<0)break;
        }
        if(braces!=0)throw new FormatException("公式的花括号不完整");
        // Newlines after a TeX comment are semantic. Keep them.
        if(!Regex.IsMatch(v,@"(?<!\\)%"))v=Regex.Replace(v,@"[ \t]*\n\s*"," ");
        return v;
    }
    static int CodeEnd(string s,int i) {
        char c=s[i];int j=i+1;
        while(j<s.Length && s[j]==c)j++;
        string token=s.Substring(i,j-i);
        if(token.Length>=3 && (i==0 || s[i-1]=='\n')) {
            int last=s.IndexOf("\n"+token,j,StringComparison.Ordinal);
            return last<0?s.Length:last+1+token.Length;
        }
        if(c=='~')return j;
        int end=s.IndexOf(token,j,StringComparison.Ordinal);
        return end<0?j:end+token.Length;
    }
    static int Close(string s,int i,string end,bool display) {
        int max=Math.Min(i+8200,s.Length);
        for(int j=i;j<max;j++) {
            if(s[j]=='\n' && (At(s,j,"\n\n") || !display && end=="$"))return -1;
            if(!At(s,j,end) || Slashes(s,j)%2!=0)continue;
            if(end=="$" && At(s,j,"$$"))return -1;
            if(end==@"\)" || end==@"\]") {
                if(j>0 && s[j-1]=='\\')continue;
            }
            return j;
        }
        return -1;
    }
    public static Plan Parse(string source,bool fromTex=false) {
        if(source.Length>80000 || source.IndexOf('\0')>=0)throw new FormatException("选区过长或包含空字符");
        string s=source.Replace("\r\n","\n").Replace("\r","\n");
        var plan=new Plan(); var para=new Block(); var buf=new StringBuilder();
        Action flush=delegate {
            if(buf.Length>0){para.Parts.Add(new Part(buf.ToString()));buf.Clear();}
        };
        Action endPara=delegate {
            flush();
            if(para.Parts.Any(p=>p.Math || p.Value.Trim().Length>0))plan.Add(para);
            para=new Block();
        };
        for(int i=0;i<s.Length;) {
            char c=s[i];
            if(c=='\x60'||c=='~'){
                int j=CodeEnd(s,i);buf.Append(s,i,j-i);i=j;continue;
            }
            if(c=='\n') {
                int j=i+1;while(j<s.Length && (s[j]==' '||s[j]=='\t'))j++;
                if(j<s.Length && s[j]=='\n'){endPara();i=j+1;while(i<s.Length && s[i]=='\n')i++;continue;}
                if(para.Parts.Count+buf.Length>0)buf.Append('\n');
                i++;continue;
            }
            if(c!='\\' && c!='$'){buf.Append(c);i++;continue;}
            bool doubled=At(s,i,@"\\(")||At(s,i,@"\\[");
            string open=null,end=null;
            if(c=='\\'){
                int k=i+(doubled?2:1);
                if(k<s.Length && (s[k]=='(' || s[k]=='[')){
                    open=s.Substring(i,k-i+1);end=new string('\\',k-i)+(s[k]=='('?")":"]");
                } else if(At(s,i,@"\\")||At(s,i,@"\$")) {buf.Append(s,i,2);i+=2;continue;}
            } else open=end=At(s,i,"$$")?"$$":"$";
            if(open==null){buf.Append(c);i++;continue;}
            bool display=open=="$$" || open.EndsWith("[");
            int start=i+open.Length,stop=Close(s,start,end,display);
            if(stop<0){
                if(open!="$")throw new FormatException("公式定界符不完整，请重新选择");
                buf.Append(c);i++;continue;
            }
            string raw=s.Substring(start,stop-start);
            if(open=="$" && (String.IsNullOrWhiteSpace(raw)||Regex.IsMatch(raw,@"^\s*\d[\d,.]*\s+(?:[a-zA-Z]{2,}|[\u4e00-\u9fff])") ||
                stop+1<s.Length && Char.IsDigit(s[stop+1]) && Char.IsDigit(s[start]))) {
                buf.Append(c);i++;continue;
            }
            string tex=Clean(raw,doubled,fromTex);
            if(display) {
                if(buf.Length>0 && buf[buf.Length-1]=='\n')buf.Length--;
                endPara();var b=new Block{Display=true};b.Parts.Add(new Part(tex));plan.Add(b);
            } else {
                flush();para.Parts.Add(new Part(tex,true));
            }
            i=stop+end.Length;
        }
        endPara();
        if(plan.Count>100 || plan.Inlines+plan.Displays>256)throw new FormatException("请分段复制");
        return plan;
    }
}
