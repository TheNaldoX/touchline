using System.Collections.Generic;
using System.IO;
using System.Text;
// Lecteur CSV minimal (RFC 4180 : guillemets, guillemets doubles, retours a la ligne dans les champs).
static class Csv
{
    public static IEnumerable<string[]> Read(string path)
    {
        using var r=new StreamReader(path,new UTF8Encoding(false));
        var row=new List<string>();var sb=new StringBuilder();bool q=false;int c;
        while((c=r.Read())>=0)
        {
            char ch=(char)c;
            if(q){if(ch=='"'){if(r.Peek()=='"'){r.Read();sb.Append('"');}else q=false;}else sb.Append(ch);continue;}
            if(ch=='"')q=true;
            else if(ch==','){row.Add(sb.ToString());sb.Clear();}
            else if(ch=='\n'||ch=='\r'){if(ch=='\r'&&r.Peek()=='\n')r.Read();row.Add(sb.ToString());sb.Clear();if(row.Count>1||row[0].Length>0)yield return row.ToArray();row=new List<string>();}
            else sb.Append(ch);
        }
        if(sb.Length>0||row.Count>0){row.Add(sb.ToString());yield return row.ToArray();}
    }
    // Lignes sous forme de dictionnaires (en-tete = premiere ligne).
    public static IEnumerable<Dictionary<string,string>> Rows(string path)
    {
        string[] head=null;
        foreach(var r in Read(path))
        {
            if(head==null){head=r;continue;}
            var d=new Dictionary<string,string>(head.Length);
            for(int i=0;i<head.Length&&i<r.Length;i++)d[head[i]]=r[i];
            yield return d;
        }
    }
}
