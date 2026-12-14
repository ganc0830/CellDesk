using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.IO;
namespace CellDesk;
public record Cell(string Raw="",string Format="general");
public sealed class Workbook {
 public const int Rows=200,Cols=26;
 public int Version{get;set;}=1;
 public string Title{get;set;}="未命名表格";
 public Dictionary<string,Cell> Cells{get;set;}=new();
 public static string Address(int row,int col)=>$"{(char)('A'+col)}{row+1}";
 public static (int Row,int Col) Locate(string a){var m=Regex.Match(a.ToUpperInvariant(),@"^\$?([A-Z])\$?([1-9][0-9]{0,2})$");if(!m.Success||!int.TryParse(m.Groups[2].Value,out int r)||r>Rows)throw new CalcError("#REF!");return(r-1,m.Groups[1].Value[0]-'A');}
 public static string Key(string a){var (r,c)=Locate(a);return Address(r,c);}
 public Cell Get(int r,int c)=>Cells.GetValueOrDefault(Address(r,c))??new();
 public void Set(int r,int c,string raw,string? format=null){if(r<0||r>=Rows||c<0||c>=Cols||raw.Length>4096)throw new InvalidDataException("超出200行、26列或每格4096字符限制。");var k=Address(r,c);var f=format??Get(r,c).Format;if(f is not ("general" or "number" or "percent" or "money"))throw new InvalidDataException("未知格式。");if(raw.Length==0&&f=="general")Cells.Remove(k);else Cells[k]=new(raw,f);}
 public void Validate(){if(Version!=1||Title is null||Title.Length>100||Cells is null||Cells.Count>Rows*Cols)throw new InvalidDataException("工作簿版本或结构无效。");foreach(var (key,c) in Cells){if(key!=Key(key)||c is null||c.Raw is null||c.Raw.Length>4096||c.Format is not ("general" or "number" or "percent" or "money"))throw new InvalidDataException("单元格结构无效。");}}
 public Workbook Clone()=>JsonSerializer.Deserialize<Workbook>(JsonSerializer.Serialize(this))!;
 public static Workbook Sample(){var b=new Workbook{Title="月度预算示例"};string[][] rows=[["项目","数量","单价","小计"],["笔记本","3","18.5","=B2*C2"],["收纳盒","2","29","=B3*C3"],["打印纸","5","22","=B4*C4"],["合计","=SUM(B2:B4)","","=SUM(D2:D4)"],["预算","","","300"],["结余","","","=D6-D5"],["预算使用率","","","=D5/D6"]];for(int r=0;r<rows.Length;r++)for(int c=0;c<rows[r].Length;c++)b.Set(r,c,rows[r][c],c==3&&r>0?(r==7?"percent":"money"):"general");return b;}
}
public sealed class CalcError(string code):Exception(code);
public record Value(double? Number=null,string Text="",string? Error=null,bool Blank=false){
 public double Numeric(){if(Error!=null)throw new CalcError(Error);if(Blank)return 0;if(Number is {} n)return n;throw new CalcError("#VALUE!");}
 public string Display(string format="general"){if(Error!=null)return Error;if(Number is not {} n)return Text;return format switch{"number"=>n.ToString("N2",CultureInfo.InvariantCulture),"percent"=>(n*100).ToString("0.00",CultureInfo.InvariantCulture)+"%","money"=>"¥ "+n.ToString("N2",CultureInfo.InvariantCulture),_=>n.ToString("G12",CultureInfo.InvariantCulture)};}
}
public sealed class Calculator(Workbook book){
 readonly Dictionary<string,Value> cache=new();readonly HashSet<string> visiting=new();int budget=1000000;
 public Value At(string address){string k;try{k=Workbook.Key(address);}catch(CalcError){return new(Error:"#REF!");}if(cache.TryGetValue(k,out var found))return found;if(--budget<0)return new(Error:"#LIMIT!");if(visiting.Contains(k))return new(Error:"#CYCLE!");if(visiting.Count>=128)return new(Error:"#LIMIT!");visiting.Add(k);Value value;
  try{string raw=book.Cells.GetValueOrDefault(k)?.Raw??"";if(raw.Length==0)value=new(Blank:true);else if(raw.StartsWith('\''))value=new(Text:raw[1..]);else if(raw.StartsWith('='))value=new(Parser.Evaluate(raw[1..],this));else if(double.TryParse(raw,NumberStyles.Float,CultureInfo.InvariantCulture,out var n)&&double.IsFinite(n))value=new(n);else value=new(Text:raw);}catch(CalcError ex){value=new(Error:ex.Message);}finally{visiting.Remove(k);}cache[k]=value;return value;
 }
 public IEnumerable<Value> Range(string from,string to){var(a,b)=Workbook.Locate(from);var(c,d)=Workbook.Locate(to);for(int r=Math.Min(a,c);r<=Math.Max(a,c);r++)for(int col=Math.Min(b,d);col<=Math.Max(b,d);col++){if(--budget<0)throw new CalcError("#LIMIT!");yield return At(Workbook.Address(r,col));}}
 sealed class Parser(string text,Calculator calc){int pos,depth;
  public static double Evaluate(string text,Calculator calc){var p=new Parser(text,calc);double v=p.Add();p.Space();if(p.pos!=text.Length)throw new CalcError("#SYNTAX!");return Check(v);}
  static double Check(double v)=>double.IsFinite(v)?v:throw new CalcError("#NUM!");
  void Space(){while(pos<text.Length&&char.IsWhiteSpace(text[pos]))pos++;}
  bool Take(char c){Space();if(pos<text.Length&&text[pos]==c){pos++;return true;}return false;}
  double Add(){double v=Multiply();while(true){if(Take('+'))v=Check(v+Multiply());else if(Take('-'))v=Check(v-Multiply());else return v;}}
  double Multiply(){double v=Unary();while(true){if(Take('*'))v=Check(v*Unary());else if(Take('/')){double d=Unary();if(d==0)throw new CalcError("#DIV/0!");v=Check(v/d);}else return v;}}
  double Unary(){if(++depth>64)throw new CalcError("#LIMIT!");try{if(Take('+'))return Unary();if(Take('-'))return -Unary();return Power();}finally{depth--;}}
  double Power(){double v=Primary();while(Take('%'))v/=100;if(Take('^'))v=Check(Math.Pow(v,Unary()));return v;}
  string Word(){Space();int start=pos;while(pos<text.Length&&(char.IsLetterOrDigit(text[pos])||text[pos]=='$'))pos++;return text[start..pos].ToUpperInvariant();}
  double Primary(){Space();if(Take('(')){var v=Add();if(!Take(')'))throw new CalcError("#SYNTAX!");return v;}if(pos>=text.Length)throw new CalcError("#SYNTAX!");
   if(char.IsDigit(text[pos])||text[pos]=='.'){var m=Regex.Match(text[pos..],@"^(?:\d+(?:\.\d*)?|\.\d+)(?:[eE][+-]?\d+)?");if(!m.Success)throw new CalcError("#SYNTAX!");pos+=m.Length;if(!double.TryParse(m.Value,NumberStyles.Float,CultureInfo.InvariantCulture,out double n))throw new CalcError("#NUM!");return Check(n);}
   string word=Word();if(word.Length==0)throw new CalcError("#SYNTAX!");if(!Take('('))return calc.At(word).Numeric();
   var values=new List<double>();int argCount=0;if(!Take(')')){do{argCount++;int saved=pos;string first=Word();if(first.Length>0&&Take(':')){string last=Word();foreach(var value in calc.Range(first,last)){if(value.Error!=null)throw new CalcError(value.Error);if(value.Number is {} n)values.Add(n);}}else{pos=saved;
     // A bare cell argument ignores text for aggregate functions, like range arguments.
     string reference=Word();Space();if(Regex.IsMatch(reference,@"^\$?[A-Z]+\$?\d+$")&&(pos<text.Length&&(text[pos]==','||text[pos]==')'))){var value=calc.At(reference);if(value.Error!=null)throw new CalcError(value.Error);if(value.Number is {} n)values.Add(n);else if(word is "ABS" or "ROUND")values.Add(value.Numeric());}
     else{pos=saved;values.Add(Add());}}
    }while(Take(','));if(!Take(')'))throw new CalcError("#SYNTAX!");}
   double result=word switch{"SUM"=>values.Sum(),"COUNT"=>values.Count,"AVERAGE"=>values.Count>0?values.Average():throw new CalcError("#DIV/0!"),"MIN"=>values.Count>0?values.Min():0,"MAX"=>values.Count>0?values.Max():0,"ABS"=>argCount==1&&values.Count==1?Math.Abs(values[0]):throw new CalcError("#ARGS!"),"ROUND"=>Round(values,argCount),_=>throw new CalcError("#NAME?")};return Check(result);
  }
  static double Round(List<double> v,int count){if(count!=2||v.Count!=2||v[1]!=Math.Truncate(v[1])||v[1]<0||v[1]>12)throw new CalcError("#ARGS!");return Math.Round(v[0],(int)v[1],MidpointRounding.AwayFromZero);}
 }
}
