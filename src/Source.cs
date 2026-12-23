using System;
using System.Net;
using System.Linq;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

// Parse only inert text, not live DOM. Never load images or follow links.
internal static class Source {
    sealed class Node {
        internal string Name="",Classes="",Tex="",Text="",Href="";
        internal List<Node> All=new List<Node>();
        internal bool Has(string cls){return (" "+Classes+" ").Contains(" "+cls+" ");}
        internal string Contents(){return Text+String.Concat(All.Select(n=>n.Contents()));}
        internal string Annotation(){
            if(Tex.Length>0)return Tex;
            if(Name=="annotation" && Has("tex-source"))return Contents();
            foreach(Node n in All){string t=n.Annotation();if(t.Length>0)return t;}
            return "";
        }
        internal void Emit(StringBuilder b,bool display=false,int depth=0,bool tight=false) {
            if(Name=="script"||Name=="style"||Name=="svg"||Name=="noscript"||Name=="button")return;
            if(Name=="img"){b.Append("〔").Append(Text.Length==0?"图片":Text).Append("〕");return;}
            if(Name=="br"){b.Append('\n');return;}
            if(Name=="hr"){b.Append("\n\n---\n\n");return;}
            if(Name=="ol"||Name=="ul"){
                if(b.Length>0 && b[b.Length-1]!='\n')b.Append('\n');
                foreach(var item in All.Where(i=>i.Name=="li")){
                    b.Append(' ',depth*2).Append(Name=="ol"?"1. ":"- ");
                    foreach(var child in item.All)child.Emit(b,false,depth+1,true);
                    if(b[b.Length-1]!='\n')b.Append('\n');
                }
                if(depth==0)b.Append('\n');
                return;
            }
            if(Name=="table"||Name=="thead"||Name=="tbody"||Name=="tfoot"){
                if(Name=="table")b.Append("\n\n");
                foreach(var child in All.Where(c=>c.Name!="#"))child.Emit(b);
                if(Name=="table")b.Append('\n');
                return;
            }
            if(Name=="tr"){
                var cells=All.Where(c=>c.Name=="td"||c.Name=="th").ToList();
                b.Append("|");
                foreach(var col in cells){
                    var cell=new StringBuilder();foreach(var child in col.All)child.Emit(cell,false,depth,true);
                    b.Append(cell.ToString().Trim().Replace("\n"," ").Replace("|",@"\|")).Append('|');
                }
                b.Append('\n');
                if(cells.Any(c=>c.Name=="th"))b.Append("|"+String.Concat(cells.Select(c=>"---|"))+"\n");
                return;
            }
            if(Name=="pre"||Name=="code"){
                string fence=Name=="pre"?"\n\n\x60\x60\x60\n":"\x60";
                b.Append(fence).Append(Contents()).Append(Name=="pre"?"\n\x60\x60\x60\n\n":"\x60");return;
            }
            display=display || Has("katex-display") || Has("math-display") || Has("math-block") || Has("block-math") || Has("display-math");
            if(Has("katex") || Has("katex-display") || Name=="math" || Tex.Length>0 || Has("notion-text-equation-token")){
                string v=Has("notion-text-equation-token")?Contents().Trim('$'):Annotation();
                if(String.IsNullOrWhiteSpace(v))throw new FormatException("渲染的公式缺少完整 TeX 源码，请扩大选区或复制原文");
                v=v.Trim();
                if((v.StartsWith(@"\[")&&v.EndsWith(@"\]"))||(v.StartsWith(@"\(")&&v.EndsWith(@"\)"))||
                    (v.StartsWith("$")&&v.EndsWith("$")))b.Append(v);
                else b.Append(display?@"\[":@"\(").Append(v).Append(display?@"\]":@"\)");
                return;
            }
            if(Has("katex-html")||Name=="annotation")throw new FormatException("选区从公式中间开始，请重新选择");
            if(Name=="#"){b.Append(Regex.Replace(Text,@"[\t\r\n ]+"," "));return;}
            if(Name=="a" && Href!=""){b.Append('[').Append(Contents()).Append("](").Append(Href).Append(')');return;}
            bool heading=Regex.IsMatch(Name,"^h[1-3]$");
            bool para=!tight && (Name=="p"||Name=="li"||Name=="blockquote"||heading);
            if(para && b.Length>0 && b[b.Length-1]!='\n')b.Append("\n\n");
            if(heading)b.Append('#',Name[1]-'0').Append(' ');
            if(Name=="blockquote")b.Append("> ");
            string mark=Name=="b"||Name=="strong"?"**":Name=="i"||Name=="em"?"*":Name=="s"||Name=="del"?"~~":"";
            b.Append(mark);
            foreach(var n in All)n.Emit(b,display,depth,tight||Name=="blockquote");
            b.Append(mark);
            if(para)b.Append("\n\n");
            if(Name=="td"||Name=="th")b.Append('\t');
        }
    }
    static string Attr(string tag,string name) {
        var m=Regex.Match(tag,@"\s"+name+@"\s*=\s*(?:""([^""]*)""|'([^']*)'|([^\s>]+))",RegexOptions.IgnoreCase);
        return m.Success?WebUtility.HtmlDecode(m.Groups[1].Value+m.Groups[2].Value+m.Groups[3].Value):"";
    }
    internal static string Recover(string html) {
        if(html.Length>1500000)throw new FormatException("富文本太长，请缩小选区");
        var root=new Node();var stack=new List<Node>{root};
        var tokens=new Regex(@"<!--[\s\S]*?-->|<(/?)([a-zA-Z][\w:-]*)\b(?:[^<>""']|""[^""]*""|'[^']*')*>|[^<]+|<",RegexOptions.None,TimeSpan.FromSeconds(1));
        int count=0;
        foreach(Match m in tokens.Matches(html)){
            if(++count>90000 || stack.Count>140)throw new FormatException("富文本结构太复杂");
            string tag=m.Value,name=m.Groups[2].Value.ToLowerInvariant();
            if(tag.StartsWith("<!--"))continue;
            if(m.Groups[1].Value=="/"){
                int pos=stack.FindLastIndex(n=>n.Name==name);
                if(pos>0)stack.RemoveRange(pos,stack.Count-pos);
                continue;
            }
            var node=new Node{Name=name};stack.Last().All.Add(node);
            if(name==""){node.Name="#";node.Text=WebUtility.HtmlDecode(tag).Replace('\u00a0',' ');continue;}
            node.Classes=Attr(tag,"class");
            if(name=="img")node.Text=Attr(tag,"alt");
            if(name=="a"){
                Uri u;
                if(Uri.TryCreate(Attr(tag,"href"),UriKind.Absolute,out u) && (u.Scheme=="https" || u.Scheme=="http") && u.UserInfo.Length==0)
                    node.Href=u.AbsoluteUri;
            }
            if(name=="annotation" && Attr(tag,"encoding").ToLowerInvariant().Contains("tex"))node.Classes+=" tex-source";
            foreach(var k in new[]{"data-latex","data-tex","data-math","alttext"}) {
                string value=Attr(tag,k);
                if(value.Length==0 || value=="true" || value=="false" || value=="inline" || value=="block")continue;
                node.Tex=value;break;
            }
            if(Attr(tag,"display")=="block"||Attr(tag,"data-display")=="true"||Attr(tag,"data-math-type")=="block")node.Classes+=" math-block";
            if(!tag.EndsWith("/>") && !Regex.IsMatch(name,@"^(?:br|hr|img|meta|link|input|source|wbr|col|area|base|embed|param|track)$"))stack.Add(node);
        }
        var buf=new StringBuilder();root.Emit(buf);
        return Regex.Replace(buf.ToString(),@"\n[ \n\t]*\n","\n\n").Trim('\n');
    }
    internal static Plan Parse(Clip.Snapshot s) {
        // Selection inside a Markdown source listing: treat the source as input
        // only when a whole rich-code container and clear prose markup agree.
        if(Regex.IsMatch(s.Html,@"^\s*(?:<!--[\s\S]*?-->\s*)?<(?:pre|code)\b",RegexOptions.IgnoreCase) &&
           Regex.IsMatch(s.Plain,@"(?m)^#{1,3} ") && Regex.IsMatch(s.Plain,@"\\[\[(]|\$\$"))
            return MathParser.Parse(s.Plain);
        bool math=Regex.IsMatch(s.Html,@"katex|application/x-tex|data-(?:tex|math|latex)\s*=|notion-text-equation-token|<math\b",RegexOptions.IgnoreCase);
        bool styled=Regex.IsMatch(s.Html,@"<(?:strong|em|b|i|s|del|a|ol|ul|table|tr|h[1-3]|blockquote|hr|code)\b",RegexOptions.IgnoreCase);
        if(math||styled){
            try {
                string htmlText=Recover(s.Html);
                var plan=MathParser.Parse(htmlText,true);
                if(plan.Inlines+plan.Displays>0 || (styled&&!math&&plan.Count>0))return plan;
            } catch(FormatException) {
                if(!s.Plain.Contains(@"\(")&&!s.Plain.Contains(@"\[")&&!s.Plain.Contains("$"))throw;
            }
        }
        return MathParser.Parse(s.Plain);
    }
}
