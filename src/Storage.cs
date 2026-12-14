using System.IO;
using System.Text;
using System.Text.Json;
namespace CellDesk;
public static class Storage {
 public static string Root=>Environment.GetEnvironmentVariable("CELLDESK_DATA")??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CellDesk","data");
 public static JsonSerializerOptions Options=new(){WriteIndented=true};
 public static Workbook Read(string path){if(new FileInfo(path).Length>10*1024*1024)throw new InvalidDataException("文件超过10MB限制。");var b=JsonSerializer.Deserialize<Workbook>(File.ReadAllText(path),Options)??throw new InvalidDataException("工作簿为空。");b.Validate();return b;}
 public static void Write(string path,Workbook b){b.Validate();string text=JsonSerializer.Serialize(b,Options);if(Encoding.UTF8.GetByteCount(text)>10*1024*1024)throw new InvalidDataException("工作簿超过10MB限制。");if(File.Exists(path)){bool valid=true;try{Read(path);}catch{valid=false;}if(!valid)File.Move(path,path+".corrupt-"+Guid.NewGuid().ToString("N"));}Atomic(path,text);}
 public static void Atomic(string path,string text){path=Path.GetFullPath(path);Directory.CreateDirectory(Path.GetDirectoryName(path)!);string tmp=path+".tmp-"+Guid.NewGuid().ToString("N");try{using(var f=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){byte[] bytes=new UTF8Encoding(true).GetPreamble().Concat(Encoding.UTF8.GetBytes(text)).ToArray();f.Write(bytes);f.Flush(true);}if(File.Exists(path))File.Replace(tmp,path,path+".bak");else File.Move(tmp,path);}finally{if(File.Exists(tmp))File.Delete(tmp);}}
 public static (Workbook Book,string Warning) Restore(){string p=Path.Combine(Root,"autosave.gcsheet.json");foreach(string candidate in new[]{p,p+".bak"})if(File.Exists(candidate)){try{return(Read(candidate),candidate==p?"":"已恢复上一有效备份。损坏主档保留在数据目录。");}catch{if(candidate==p)File.Copy(p,Path.Combine(Root,"corrupt-"+Guid.NewGuid().ToString("N")+".json"));}}return(new Workbook(),File.Exists(p)?"恢复档不可读，已保留原件并创建空表。":"");}
 public static List<List<string>> Parse(string text,char delimiter=','){
  if(text.Length>10*1024*1024)throw new InvalidDataException("文本超过10MB限制。");text=text.TrimStart('\uFEFF');var rows=new List<List<string>>();var row=new List<string>();var value=new StringBuilder();bool quoted=false,closed=false,started=false,ended=false;
  void Field(){if(value.Length>4096)throw new InvalidDataException("单元格超过4096字符。");row.Add(value.ToString());value.Clear();closed=false;started=false;if(row.Count>Workbook.Cols)throw new InvalidDataException("最多26列。");}
  void Row(){Field();rows.Add(row);row=new();if(rows.Count>Workbook.Rows)throw new InvalidDataException("最多200行。");}
  for(int i=0;i<text.Length;i++){char c=text[i];ended=false;if(quoted){if(c=='"'){if(i+1<text.Length&&text[i+1]=='"'){value.Append('"');i++;}else{quoted=false;closed=true;}}else value.Append(c);continue;}if(c==delimiter){Field();continue;}if(c is '\r' or '\n'){if(c=='\r'&&i+1<text.Length&&text[i+1]=='\n')i++;Row();ended=true;continue;}if(closed)throw new InvalidDataException("CSV引号后存在额外字符。");if(c=='"'){if(started)throw new InvalidDataException("CSV引号必须从字段开头开始。");quoted=true;started=true;}else{value.Append(c);started=true;}}
  if(quoted)throw new InvalidDataException("CSV引号没有闭合。");if(!ended&&(text.Length>0||rows.Count==0))Row();return rows;
 }
 public static string Literal(string s)=>s.StartsWith('=')||s.StartsWith('\'')?"'"+s:s;
 public static void Paste(Workbook b,List<List<string>> rows,int r,int c,bool literal){if(r<0||c<0||r+rows.Count>Workbook.Rows||rows.Any(x=>c+x.Count>Workbook.Cols))throw new InvalidDataException("粘贴范围超出表格，未修改任何单元格。");foreach(var row in rows)foreach(var s in row)if(s.Length+(literal&&s.StartsWith('=')?1:0)>4096)throw new InvalidDataException("粘贴单元格过长。");var trial=b.Clone();for(int i=0;i<rows.Count;i++)for(int j=0;j<rows[i].Count;j++)trial.Set(r+i,c+j,literal?Literal(rows[i][j]):rows[i][j]);trial.Validate();b.Cells=trial.Cells;}
 public static string Quote(string value,char delimiter)=>value.IndexOfAny([delimiter,'"','\r','\n'])>=0?"\""+value.Replace("\"","\"\"")+"\"":value;
 public static string Delimited(IEnumerable<IEnumerable<string>> rows,char delimiter=',')=>string.Join("\r\n",rows.Select(r=>string.Join(delimiter,r.Select(s=>Quote(s,delimiter)))))+"\r\n";
 public static string Export(Workbook b){var calc=new Calculator(b);int lastR=0,lastC=0;foreach(string k in b.Cells.Keys){var(r,c)=Workbook.Locate(k);lastR=Math.Max(lastR,r);lastC=Math.Max(lastC,c);}return Delimited(Enumerable.Range(0,lastR+1).Select(r=>Enumerable.Range(0,lastC+1).Select(c=>{var v=calc.At(Workbook.Address(r,c));if(v.Number is {} n)return n.ToString("R",System.Globalization.CultureInfo.InvariantCulture);string s=v.Error??v.Text;string trimmed=s.TrimStart();return trimmed.Length>0&&"=+-@\t\r".Contains(trimmed[0])?"'"+s:s;})));}
}
