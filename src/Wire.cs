using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Linq;
using System.Web.Script.Serialization;
using System.Net;

// Experimental clipboard adapter only. These objects are not Notion REST requests.
internal class Wire {
    internal const string Custom="Chromium Web Custom MIME Data Format";
    internal const string Single="text/_notion-text-production";
    internal const string Multi="text/_notion-multi-text-production";
    internal readonly Dictionary<string,string> Types=new Dictionary<string,string>();
    internal string Plain,Html;
    static string NewId(){return Guid.NewGuid().ToString();}
    static object[] Runs(Block b) {
        return b.Parts.Select(p=>p.Math ? new object[]{"\u204d",new object[]{new[]{"e",p.Value}}}:
            p.Marks.Count==0?new object[]{p.Value}:new object[]{p.Value,p.Marks}).Cast<object>().ToArray();
    }
    static string Tag(Block b) {
        if(b.Display)return "<p>$$<br>\n"+WebUtility.HtmlEncode(b.Parts[0].Value)+"<br>\n$$</p>";
        return "<p>"+String.Concat(b.Parts.Select(p=>{
            string v=WebUtility.HtmlEncode(p.Value).Replace("\n","<br>");
            return p.Math?"<span contenteditable=\"false\" class=\"notion-text-equation-token\">"+v+"</span>":v;
        }))+"</p>";
    }
    static object AddTree(Block b,string id,string parent,string space,Dictionary<string,object> dict,
                          Func<string,object> ptr,string[] columns) {
        var record=new Dictionary<string,object>{
            {"id",id},{"version",1},{"type",b.Display?"equation":b.Kind},{"parent_id",parent},
            {"parent_table","block"},{"alive",true},{"space_id",space}
        };
        if(b.Kind=="table") {
            columns=Enumerable.Range(0,b.Children[0].Cells.Count).Select(k=>k.ToString("x4")).ToArray();
            record["format"]=new{table_block_column_order=columns,table_block_column_header=b.Header,table_block_row_header=false};
        } else if(b.Kind=="table_row") {
            var fields=new Dictionary<string,object>();
            for(int i=0;i<columns.Length;i++)fields[columns[i]]=Runs(b.Cells[i]);
            record["properties"]=fields;
        } else if(b.Kind=="code")record["properties"]=new{title=Runs(b),language=new[]{new[]{b.Language}}};
        else if(b.Kind!="divider")record["properties"]=new{title=Runs(b)};
        var kids=new List<object>();var ids=new List<string>();
        foreach(Block child in b.Children) {
            string sub=NewId();ids.Add(sub);
            kids.Add(AddTree(child,sub,id,space,dict,ptr,columns));
        }
        if(ids.Count>0)record["content"]=ids;
        dict[id]=new{spaceId=space,value=record};
        return new{value=ptr(id),children=kids};
    }
    internal Wire(Plan input) {
        if(input.Count==0)throw new FormatException("没有文本");
        Plain=input.Plain;
        Html=String.Join("\n",input.Select(Tag));
        var json=new JavaScriptSerializer();
        var rows=Markdown.Render(input);
        if(rows.Count==1 && !rows[0].Display && rows[0].Kind=="text") {
            var b=rows[0];
            Types[Single]=json.Serialize(new{blockType="text",editing=Runs(b),selection=new{startIndex=0,endIndex=b.Length},action="copy"});
            return;
        }
        // A cross-paragraph text selection needs editable endpoints.
        if(rows.First().Display || rows.First().Kind!="text")rows.Insert(0,new Block());
        if(rows.Last().Display || rows.Last().Kind!="text")rows.Add(new Block());
        string space=NewId(),root=NewId();
        Func<string,object> ptr=id=>new{table="block",id=id,spaceId=space};
        var children=new List<object>();var blocks=new List<object>();var ids=new List<string>();
        foreach(Block b in rows) {
            string id=NewId();ids.Add(id);
            var dict=new Dictionary<string,object>();
            children.Add(AddTree(b,id,root,space,dict,ptr,null));
            blocks.Add(new{blockId=id,blockSubtree=new{__version__=3,block=dict}});
        }
        Func<int,bool,object> edge=(i,isEnd)=>new{copiedText=Runs(rows[i]),textIndex=isEnd?rows[i].Length:0,
            attributePath=new[]{"properties","title"},pointerPath=new[]{ptr(root),ptr(ids[i])}};
        Types[Multi]=json.Serialize(new {
            blockSelection=new {blocks=blocks,action="copy",wasContiguousSelection=true},
            tree=new {value=ptr(root),children=children},
            multiTextSelection=new{start=edge(0,false),end=edge(rows.Count-1,true)},action="copy"
        });
    }
    static void String16(BinaryWriter w,string value) {
        w.Write(value.Length);w.Write(Encoding.Unicode.GetBytes(value));
        if(value.Length%2==1)w.Write((ushort)0);
    }
    internal byte[] Pack() {
        using(var mem=new MemoryStream()) using(var w=new BinaryWriter(mem)){
            w.Write(0);w.Write(Types.Count);
            foreach(var kv in Types){String16(w,kv.Key);String16(w,kv.Value);}
            mem.Position=0;w.Write((int)mem.Length-4);
            return mem.ToArray();
        }
    }
    internal byte[] CFHtml() {
        const string fmt="Version:1.0\r\nStartHTML:{0:D10}\r\nEndHTML:{1:D10}\r\nStartFragment:{2:D10}\r\nEndFragment:{3:D10}\r\n";
        const string prefix="<html><body><!--StartFragment-->",suffix="<!--EndFragment--></body></html>";
        int start=String.Format(fmt,0,0,0,0).Length,a=start+prefix.Length,z=a+Encoding.UTF8.GetByteCount(Html);
        return Encoding.UTF8.GetBytes(String.Format(fmt,start,z+suffix.Length,a,z)+prefix+Html+suffix+"\0");
    }
}
