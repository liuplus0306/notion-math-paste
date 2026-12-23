using System;
using System.Text;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;

// A small block parser. Math has already been isolated, so characters in TeX
// (underscores, stars, vertical bars) never participate in Markdown matching.
internal sealed class Markdown {
    readonly List<Part> math=new List<Part>();
    readonly List<Block> rows=new List<Block>();
    readonly List<KeyValuePair<int,Block>> nesting=new List<KeyValuePair<int,Block>>();
    const string marker=@"\uE000(\d+)\uE001";
    static readonly Regex inline=new Regex(marker+@"|(\x60+)([^\n]*?)\2|(?<!!)\[([^\]\n]{1,1000})\]\((https?://[^\s()]{1,2048})\)|(\*\*|~~|(?<![a-zA-Z0-9])__|\*|(?<![a-zA-Z0-9])_)(?=\S)(.+?)(?<=\S)\6(?![a-zA-Z0-9])",RegexOptions.None,TimeSpan.FromMilliseconds(400));
    void Span(Block target,string s,List<string[]> marks,int depth) {
        if(depth>7)throw new FormatException("样式嵌套过深");
        int i=0;
        Action<string> put=t=>{if(t.Length>0)target.Parts.Add(new Part(t){Marks=marks});};
        foreach(Match m in inline.Matches(s)){
            put(s.Substring(i,m.Index-i));i=m.Index+m.Length;
            if(m.Groups[1].Success){target.Parts.Add(math[int.Parse(m.Groups[1].Value)]);continue;}
            var copy=marks.ToList();
            if(m.Groups[2].Success){
                copy.Add(new[]{"c"});target.Parts.Add(new Part(m.Groups[3].Value){Marks=copy});
            }else if(m.Groups[4].Success){
                Uri u;
                if(Uri.TryCreate(m.Groups[5].Value,UriKind.Absolute,out u) && u.UserInfo.Length==0){
                    copy.Add(new[]{"a",u.AbsoluteUri});Span(target,m.Groups[4].Value,copy,depth+1);
                }else put(m.Value);
            }else {
                string token=m.Groups[6].Value;
                copy.Add(new[]{token=="~~"?"s":token.Length==2?"b":"i"});
                Span(target,m.Groups[7].Value,copy,depth+1);
            }
        }
        put(s.Substring(i));
    }
    Block Make(string kind,string body){
        var block=new Block{Kind=kind};
        Span(block,body,new List<string[]>(),0);
        return block;
    }
    static string[] Cells(string line){
        line=line.Trim();
        if(line.StartsWith("|"))line=line.Substring(1);
        if(line.EndsWith("|") && !line.EndsWith(@"\|"))line=line.Substring(0,line.Length-1);
        return Regex.Split(line,@"(?<!\\)\|").Select(c=>c.Trim().Replace(@"\|","|")).ToArray();
    }
    int Table(string[] lines,int index) {
        if(!lines[index].Contains("|") || index+1>=lines.Length)return 0;
        string[] first=Cells(lines[index]),sep=Cells(lines[index+1]);
        if(first.Length<2 || first.Length>36 || first.Length!=sep.Length)return 0;
        bool header=sep.All(c=>Regex.IsMatch(c,@"^:?-{3,}:?$"));
        if(!header && !(lines[index].Trim().StartsWith("|") && lines[index].Trim().EndsWith("|")))return 0;
        var table=new Block{Kind="table",Header=header};
        int j=index;
        for(;j<lines.Length && lines[j].Contains("|");j++){
            if(j==index+1 && header)continue;
            string[] parts=Cells(lines[j]);if(parts.Length!=first.Length)return 0;
            table.Children.Add(new Block{Kind="table_row",Cells=parts.Select(c=>Make("text",c)).ToList()});
        }
        if(table.Children.Count<2)return 0;
        if(table.Children.Count>100)throw new FormatException("表格超过 100 行");
        rows.Add(table);return j-index;
    }
    static string Language(string hint) {
        switch(hint.Trim().ToLowerInvariant()){
            case "py":case "python":return "Python";
            case "js":case "javascript":return "JavaScript";
            case "c":return "C";case "cpp":case "c++":return "C++";
            case "latex":return "LaTeX";case "matlab":return "MATLAB";
            case "bash":return "Bash";case "json":return "JSON";case "sql":return "SQL";
            default:return "Plain Text";
        }
    }
    void ReadBlock(Block raw) {
        if(raw.Display){rows.Add(raw);nesting.Clear();return;}
        var src=new StringBuilder();
        foreach(var p in raw.Parts) {
            if(p.Math){src.Append('\uE000').Append(math.Count).Append('\uE001');math.Add(p);}
            else {
                if(p.Value.Contains("\uE000")||p.Value.Contains("\uE001"))throw new FormatException("文本含保留字符");
                src.Append(p.Value);
            }
        }
        string[] lines=src.ToString().Split('\n');
        var paragraph=new List<string>();
        Action finish=delegate{
            if(paragraph.Count>0){rows.Add(Make("text",String.Join(" ",paragraph)));paragraph.Clear();}
        };
        for(int i=0;i<lines.Length;i++) {
            string line=lines[i],trim=line.Trim();
            var item=Regex.Match(line,@"^([ \t]*)([-+*]|\d+[.)])\s+(.+)$");
            if(item.Success){
                finish();int level=item.Groups[1].Value.Replace("\t","    ").Length;
                var b=Make(item.Groups[2].Length==1?"bulleted_list":"numbered_list",item.Groups[3].Value);
                while(nesting.Count>0 && nesting.Last().Key>=level)nesting.RemoveAt(nesting.Count-1);
                if(nesting.Count>6)throw new FormatException("列表嵌套过深");
                if(nesting.Count==0)rows.Add(b);else nesting.Last().Value.Children.Add(b);
                nesting.Add(new KeyValuePair<int,Block>(level,b));continue;
            }
            nesting.Clear();
            var fence=Regex.Match(trim,@"^(\x60{3,}|~{3,})(.*)$");
            if(fence.Success){
                finish();var code=new List<string>();
                while(++i<lines.Length && lines[i].Trim()!=fence.Groups[1].Value)code.Add(lines[i]);
                string literal=Regex.Replace(String.Join("\n",code),marker,m=>"$"+math[int.Parse(m.Groups[1].Value)].Value+"$");
                var cb=new Block{Kind="code",Language=Language(fence.Groups[2].Value)};
                cb.Parts.Add(new Part(literal));rows.Add(cb);continue;
            }
            if(trim.Contains("|") && i+1<lines.Length && lines[i+1].Contains("|")){
                finish();int n=Table(lines,i);if(n>0){i+=n-1;continue;}
            }
            var head=Regex.Match(trim,@"^(#{1,3})\s+(.*)$");
            if(head.Success){finish();rows.Add(Make(new[]{"","header","sub_header","sub_sub_header"}[head.Groups[1].Length],head.Groups[2].Value));}
            else if(trim.StartsWith(">")){finish();rows.Add(Make("quote",trim.Substring(1).TrimStart()));}
            else if(Regex.IsMatch(trim,@"^(?:-{3,}|\*{3,}|_{3,})$")){finish();rows.Add(new Block{Kind="divider"});}
            else if(trim.Length==0)finish();
            else paragraph.Add(line);
        }
        finish();
    }
    internal static List<Block> Render(Plan plan){
        var x=new Markdown();
        foreach(var b in plan)x.ReadBlock(b);
        if(x.rows.Count==0 || x.rows.Count>150)throw new FormatException("请选择 1 至 150 个区块");
        return x.rows;
    }
}
