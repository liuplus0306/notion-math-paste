using System;
using System.Text;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;
using System.Collections.Generic;
internal class Tests {
    static int n;
    static void Test(bool ok,string name) {
        if(!ok)throw new Exception("FAIL: "+name);
        Console.WriteLine("PASS  "+name);n++;
    }
    static bool Reject(string s){try{MathParser.Parse(s);return false;}catch(FormatException){return true;}}
    static void Main() {
        string raw=File.ReadAllText("tests/example.md").Replace("\r\n","\n");
        var bp=MathParser.Parse(raw);
        Test(bp.Inlines==7 && bp.Displays==2,"Sample: 7 inline / 2 display");
        Test(bp.Where(b=>b.Display).Last().Plain.Contains(@"\log_2 p_i"),"Log loss");
        Test(bp.Where(b=>b.Display).First().Plain.Contains(@"\widehat{\mu}"),"Point estimate");
        Test(bp.Plain.Contains("0.012")&&bp.Plain.Contains("合成数据"),"table and label preserved literally");
        var p=MathParser.Parse(raw.Split(new[]{"\n\n"},StringSplitOptions.None)[2]);
        Test(p.Inlines==3 && p.Count==1,"partial paragraph");
        var single=new Wire(p);
        Test(single.Types.ContainsKey(Wire.Single),"single format");
        var sl=MathParser.Parse(@"给定 \(a\) 与 $b_2$ 和 $ \gamma $");
        Test(sl.Inlines==3,"several inline equations");
        var display=MathParser.Parse(@"\[f^\star=\arg\min_f L(f)\]");
        Test(display.Count==1 && display.Displays==1,"standalone display");
        Test(new Wire(display).Types[Wire.Multi].Contains("equation"),"standalone with editable endpoints");
        string partial="| A | 1 | 2 |\n| B | 3 | 4 |";
        Test(MathParser.Parse(partial).Plain==partial,"partial table left literal");
        Test(MathParser.Parse(@"\\(\\rho\\)").Plain==@"$\rho$","doubled enclosing escapes");
        Test(MathParser.Parse(@"\(F\_N(\boldsymbol\ell)\)").Plain==@"$F_N(\boldsymbol\ell)$","escaped subscript");
        Test(MathParser.Parse(@"\(\text{file\_name}\)").Plain.Contains(@"\_"),"text underscore preserved");
        Test(MathParser.Parse(@"$$\begin{matrix}a&b\\c&d\end{matrix}$$").Plain.Contains(@"b\\c"),"matrix row break preserved");
        Test(MathParser.Parse("$$\n\\int_0^1\n x^2 dx\n$$").Displays==1,"multi-line integral");
        Test(MathParser.Parse("\x60$x$\x60 \n\x60\x60\x60js\n\\(a\\)\n\x60\x60\x60\n$b$").Inlines==1,"skip code");
        Test(MathParser.Parse(@"花费 $5 和 $10，另有 \$x").Inlines==0,"currency");
        Test(Reject(@"text \[x"),"unclosed");
        Test(Reject(@"\(\frac{x}{y\)"),"incomplete brace");
        Test(Reject(@"\(\href{https://example.org}{x}\)"),"external commands refused");
        string html="<p>给定 <span class='katex'><math><annotation encoding='application/x-tex'>\\rho</annotation></math><span class='katex-html'>duplicate</span></span>，</p>"+
            "<span class='katex-display'><span class='katex'><annotation encoding='application/x-tex'>a &lt; b</annotation></span></span><script>bad()</script>";
        var rich=Source.Parse(new Clip.Snapshot{Plain="duplicate",Html=html});
        Test(rich.Inlines==1 && rich.Displays==1 && rich.Plain.Contains("a < b") && !rich.Plain.Contains("duplicate")&&!rich.Plain.Contains("bad"),"KaTeX rendered HTML");
        var attr=Source.Parse(new Clip.Snapshot{Html="<span data-math='x^2'>x2</span>"});
        Test(attr.Plain=="$x^2$","data-math");
        var w=new Wire(bp);
        Test(Clip.Fragment(w.CFHtml())==w.Html,"CF_HTML UTF-8 offsets");
        Test(!new Wire(MathParser.Parse(@"<img src=x> $x$")).Html.Contains("<img"),"escape HTML");
        int pos=8;byte[] bytes=w.Pack();
        Test(BitConverter.ToInt32(bytes,0)==bytes.Length-4 && Clip.ReadString(bytes,ref pos)==Wire.Multi && Clip.ReadString(bytes,ref pos)==w.Types[Wire.Multi]&&pos==bytes.Length,"Chromium Pickle round trip");
        var json=new JavaScriptSerializer();
        var obj=json.Deserialize<Dictionary<string,object>>(single.Types[Wire.Single]);
        Test((int)((Dictionary<string,object>)obj["selection"])["endIndex"]==p[0].Length,"selection length");
        Test(!w.Types[Wire.Multi].Contains("created_by_id"),"no account IDs");
        Test(MathParser.Parse("x \\(a\\)\n\n\\[x\\]\n\nz").Select(b=>b.Display).SequenceEqual(new[]{false,true,false}),"block ordering");
        var rendered=Markdown.Render(bp);
        Test(rendered.Count(b=>b.Kind=="bulleted_list")==3 && rendered.Count(b=>b.Kind=="sub_sub_header")==3 && rendered.First().Kind=="sub_header","Sample list and headings");
        var table=rendered.Single(b=>b.Kind=="table");
        Test(table.Header && table.Children.Count==4 && table.Children.All(b=>b.Cells.Count==3),"Sample simple table 4x3");
        Test(table.Children.First().Cells[1].Plain.Contains("10⁻⁵") && table.Children.First().Cells[2].Plain.Contains("10⁻⁶"),"superscript minus signs");
        Test(table.Children.Last().Cells[2].Plain=="0.006"&&rendered.Last().Parts.First().Marks[0][0]=="b","Sample last cell and bold");
        var nohead=Markdown.Render(MathParser.Parse(partial)).Single();
        Test(nohead.Kind=="table"&&!nohead.Header&&nohead.Children.Count==2,"partial rows 2x3");
        var multi=Markdown.Render(MathParser.Parse("1. first\n   - $x$\n2. second\n> c\n---\n\x60\x60\x60python\nprint('$x$')\n\x60\x60\x60"));
        Test(multi.First().Children.Single().Parts.First().Math && multi[1].Kind=="numbered_list","nested math");
        Test(multi[2].Kind=="quote"&&multi[3].Kind=="divider"&&multi[4].Kind=="code"&&multi[4].Plain=="print('$x$')","quote divider code");
        var rt=Markdown.Render(MathParser.Parse("**B** *I* ~~D~~ \x60x\x60 [L](https://www.notion.com)")).First();
        Test(String.Concat(rt.Parts.SelectMany(r=>r.Marks.Select(a=>a[0])))=="bisca","rich text and safe link");
        var web=Source.Parse(new Clip.Snapshot{Html="<h1>H</h1><p><strong>Bold</strong> <span data-math='x' data-math-type='inline'>x</span></p><ul><li>A<ol><li>sub</li></ol></li></ul>"});
        var blocks=Markdown.Render(web);
        Test(web.Inlines==1 && blocks[0].Kind=="header" && blocks.Last().Children.Single().Kind=="numbered_list","HTML headings and nested list");
        var ht=Source.Parse(new Clip.Snapshot{Html="<table><tr><th>Q</th><th>R</th></tr><tr><td>a</td><td>2</td></tr></table>"});
        Test(Markdown.Render(ht)[0].Kind=="table","HTML table");
        Test(Source.Parse(new Clip.Snapshot{Html=@"<span data-math='\(x_i\)'>x</span>"}).Plain=="$x_i$","wrapped data-math source");
        Test(Markdown.Render(MathParser.Parse(@"[bad](javascript:alert)")).First().Parts.All(r=>r.Marks.Count==0),"unsafe link stays literal");
        Test(Reject(@"$$x^2") && Reject(@"\(x") && Reject(new string('x',80001)),"reject truncated or oversized selections");
        Test(Source.Parse(new Clip.Snapshot{Html="<pre><code>raw</code></pre>",Plain=raw}).Inlines==7,"Markdown listing containing formulas");
        Test(Source.Recover("<p>图<img alt='结果' src='https://example.org/x'></p>")=="图〔结果〕","no remote images");
        Test(Markdown.Render(MathParser.Parse("说明**加粗**后续")).First().Parts[1].Marks[0][0]=="b","CJK rich text boundaries");
        Console.WriteLine(n+" checks passed.");
    }
}
