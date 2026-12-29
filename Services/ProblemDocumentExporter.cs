using System.Globalization;
using System.IO.Compression;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using CSharpMath.SkiaSharp;
using MathWorldAPI.DTOs;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using SkiaSharp;

namespace MathWorldAPI.Services;

public sealed record ProblemDocumentOption(string Latex, bool Correct);
public sealed record ProblemDocument(string Title,string Question,string Solution,string Stage,string Category,
    int Points,ProblemDocumentOption[] Options,JsonElement? Geometry,bool Arabic,string? GeometryAltText=null,ProblemVisualDto? QuestionVisual=null,ProblemVisualDto? SolutionVisual=null,
    string? Locale=null)
{
    public string EffectiveLocale => string.IsNullOrWhiteSpace(Locale)
        ? (Arabic ? "ar" : "en")
        : DutchSystemCopy.NormalizeLocale(Locale);
}

/// <summary>On-demand, bounded document output; text stays selectable/editable and equations are rendered.</summary>
public static class ProblemDocumentExporter
{
    private sealed record Part(string Text, string Color = "273345", bool Heading = false, byte[]? Png = null,
        float Width = 0, float Height = 0, string? OptionLabel = null, bool Correct = false);
    private const string Purple="5C24FF", Pink="FF2399";
    private static readonly Regex MathTokens = new(
        @"(\$\$[\s\S]+?\$\$|\$(?:\\.|[^$\r\n])+?\$|\\\([\s\S]+?\\\)|\\\[[\s\S]+?\\\])",
        RegexOptions.Compiled, TimeSpan.FromMilliseconds(250));
    private static byte[] Resource(string name)
    {
        using var stream=typeof(ProblemDocumentExporter).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException("Report resource missing");
        using var buffer=new MemoryStream();stream.CopyTo(buffer);return buffer.ToArray();
    }
    private static Part Picture(byte[] png,string alt,float maxWidth=420,float maxHeight=220,float scale=0.5f)
    {
        using var bmp=SKBitmap.Decode(png);
        if(bmp is null || bmp.Width<=0 || bmp.Height<=0 || bmp.Width>8192 || bmp.Height>4096)
            throw new InvalidDataException("Invalid export image");
        var ratio=Math.Min(scale,Math.Min(maxWidth/bmp.Width,maxHeight/bmp.Height));
        return new Part(alt,Png:png,Width:bmp.Width*ratio,Height:bmp.Height*ratio);
    }
    // Keep ordinary numbers and arithmetic selectable and inline. Only
    // expressions that actually require typesetting become images.
    private static string? PlainMath(string tex)
    {
        // Convert only complete, unambiguous LaTeX control words. This also
        // covers the Euclidean-algorithm expressions used in the live bank.
        var value=Regex.Replace(tex.Trim(),
            @"\\(times|div|cdot|leq|geq|neq|gcd|bmod|mod|quad|qquad)(?![A-Za-z])",
            m=>m.Groups[1].Value switch
            {
                "times"=>"×", "div"=>"÷", "cdot"=>"·", "leq"=>"≤",
                "geq"=>"≥", "neq"=>"≠", "gcd"=>"gcd", "bmod" or "mod"=>" mod ",
                "quad"=>"   ", "qquad"=>"      ", _=>m.Value
            },RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(250));
        // Literal Unicode mathematics needs no LaTeX parser. Keep it verbatim
        // and selectable; do not translate superscripts or other operators.
        return Regex.IsMatch(value,@"^[0-9A-Za-z\s.,+\-−*/=<>≤≥≠×÷·():%±∓√∞π°²³¹⁰⁴⁵⁶⁷⁸⁹⁻⁺₀₁₂₃₄₅₆₇₈₉]+$") ? value : null;
    }
    // Normalize equivalent notation for the older CSharpMath parser, only
    // within the renderer. The original source remains unchanged.
    private static string NormalizeMath(string tex)
    {
        const RegexOptions opts=RegexOptions.CultureInvariant;
        var timeout=TimeSpan.FromMilliseconds(250);
        // Keep the negation on the relation rather than dropping it.
        tex=Regex.Replace(tex,@"\\not\s*\\(geq|ge|leq|le)(?![A-Za-z])",
            m=>m.Groups[1].Value is "geq" or "ge"?@"\ngeq ":@"\nleq ",opts,timeout);
        tex=Regex.Replace(tex,@"\\(tfrac|dfrac|implies|lVert|rVert|overrightarrow)(?![A-Za-z])",
            m=>m.Groups[1].Value switch
            {
                "tfrac" or "dfrac"=>@"\frac ",
                "implies"=>@"\Rightarrow ",
                "lVert" or "rVert"=>@"\Vert ",
                "overrightarrow"=>@"\vec ",
                _=>m.Value
            },opts,timeout);
        // Equivalent parenthesized modular notation, retaining the modulus.
        tex=Regex.Replace(tex,@"\\pmod\s*\{([^{}]+)\}",m=>@"\quad(\operatorname{mod} "+m.Groups[1].Value+")",opts,timeout);
        // Explicit groups after ^/_ and single-digit fraction arguments.
        tex=Regex.Replace(tex,@"\\frac\s*([0-9])\s*([0-9])(?![0-9])",@"\frac{$1}{$2}",opts,timeout);
        tex=Regex.Replace(tex,@"([_^])([0-9])(?![0-9])","$1{$2}",opts,timeout);
        tex=Regex.Replace(tex,@"\\([A-Za-z]+)(?=[0-9])",m=>m.Value+" ",opts,timeout);
        return tex;
    }

    // Bounded, exact plain-text fallback for simple unsupported notation.
    // Complex scripts and structures still require the typesetting engine.
    private static string? SimpleNotation(string tex)
    {
        const RegexOptions opts=RegexOptions.CultureInvariant;
        var timeout=TimeSpan.FromMilliseconds(250);
        var value=Regex.Replace(tex,@"\\(sin|cos|tan|theta|lceil|rceil)(?![A-Za-z])",
            m=>m.Groups[1].Value switch
            {
                "sin"=>"sin", "cos"=>"cos", "tan"=>"tan", "theta"=>" θ",
                "lceil"=>"⌈", "rceil"=>"⌉", _=>m.Value
            },opts,timeout);
        value=Regex.Replace(value,@"\^(?:\{([0-9])\}|([0-9])(?![0-9]))",
            m=>"⁰¹²³⁴⁵⁶⁷⁸⁹"[int.Parse(m.Groups[1].Success?m.Groups[1].Value:m.Groups[2].Value,CultureInfo.InvariantCulture)].ToString(),opts,timeout);
        if(string.Equals(value,tex,StringComparison.Ordinal))return null;
        return Regex.IsMatch(value,@"^[0-9A-Za-z\s.,+\-−*/=<>≤≥≠×÷·():%±∓√∞πθ⌈⌉²³¹⁰⁴⁵⁶⁷⁸⁹⁻⁺₀₁₂₃₄₅₆₇₈₉]+$",opts,timeout)?value:null;
    }

    private static SKBitmap RenderMathBitmap(string tex,float fontSize=36)
    {
        var painter=new MathPainter{LaTeX=tex,FontSize=fontSize,TextColor=SKColors.Black};
        if(!string.IsNullOrEmpty(painter.ErrorMessage))
        {
            var normalized=NormalizeMath(tex);
            if(!string.Equals(normalized,tex,StringComparison.Ordinal))
                painter.LaTeX=normalized;
        }
        if(!string.IsNullOrEmpty(painter.ErrorMessage))throw new InvalidDataException("Unsupported LaTeX");
        using var png=painter.DrawAsStream()??throw new InvalidDataException("Equation image unavailable");
        using var buffer=new MemoryStream();png.CopyTo(buffer);
        var bitmap=SKBitmap.Decode(buffer.ToArray())??throw new InvalidDataException("Equation image unavailable");
        if(bitmap.Width<=0||bitmap.Height<=0||bitmap.Width>8192||bitmap.Height>4096)
        {
            bitmap.Dispose();throw new InvalidDataException("Invalid export image");
        }
        return bitmap;
    }

    // CSharpMath 0.5.1 does not implement \underbrace. Preserve the actual
    // annotated span using a drawn brace, rather than deleting the annotation.
    private static Part? Underbrace(string tex)
    {
        const string command=@"\underbrace";
        var at=tex.IndexOf(command,StringComparison.Ordinal);
        if(at<0||tex.IndexOf(command,at+command.Length,StringComparison.Ordinal)>=0)return null;
        var prefix=tex[..at];
        if(prefix.Count(c=>c=='{')!=prefix.Count(c=>c=='}'))return null;
        int pos=at+command.Length;
        void SkipSpaces(){while(pos<tex.Length&&char.IsWhiteSpace(tex[pos]))pos++;}
        string? ReadGroup()
        {
            SkipSpaces();
            if(pos>=tex.Length||tex[pos]!='{')return null;
            int start=++pos,depth=1;
            while(pos<tex.Length)
            {
                var c=tex[pos++];
                if(c=='\\'&&pos<tex.Length&&(tex[pos]=='{'||tex[pos]=='}')){pos++;continue;}
                if(c=='{')depth++;
                else if(c=='}'&&--depth==0)return tex[start..(pos-1)];
            }
            return null;
        }
        var body=ReadGroup();SkipSpaces();
        if(body is null||pos>=tex.Length||tex[pos++]!='_')return null;
        var annotation=ReadGroup();
        if(string.IsNullOrWhiteSpace(body)||string.IsNullOrWhiteSpace(annotation))return null;
        var suffix=tex[pos..];
        if(suffix.TrimStart().StartsWith("^")||suffix.TrimStart().StartsWith("_"))return null;
        using var left=string.IsNullOrWhiteSpace(prefix)?null:RenderMathBitmap(prefix);
        using var middle=RenderMathBitmap(body);
        using var label=RenderMathBitmap(annotation,24);
        using var right=string.IsNullOrWhiteSpace(suffix)?null:RenderMathBitmap(suffix);
        var mainHeight=Math.Max(middle.Height,Math.Max(left?.Height??0,right?.Height??0));
        const int padding=6,braceHeight=18,gap=5;
        var centerWidth=Math.Max(middle.Width,label.Width)+padding*2;
        var width=(left?.Width??0)+centerWidth+(right?.Width??0)+padding*2;
        var height=mainHeight+braceHeight+label.Height+padding*2+gap;
        if(width>8192||height>4096)throw new InvalidDataException("Invalid export image");
        using var result=new SKBitmap(width,height);
        using(var canvas=new SKCanvas(result))
        {
            canvas.Clear(SKColors.White);
            float x=padding;
            if(left!=null){canvas.DrawBitmap(left,x,padding+(mainHeight-left.Height)/2f);x+=left.Width;}
            var start=x+(centerWidth-middle.Width)/2f;
            canvas.DrawBitmap(middle,start,padding+(mainHeight-middle.Height)/2f);
            float y=padding+mainHeight+2,end=start+middle.Width,mid=(start+end)/2f;
            using var brace=new SKPath();
            brace.MoveTo(start,y);
            brace.CubicTo(start,y+8,start+5,y+9,mid-6,y+9);
            brace.QuadTo(mid,y+9,mid,y+braceHeight);
            brace.QuadTo(mid,y+9,mid+6,y+9);
            brace.CubicTo(end-5,y+9,end,y+8,end,y);
            using var pen=new SKPaint{Color=SKColors.Black,Style=SKPaintStyle.Stroke,StrokeWidth=1.6f,IsAntialias=true};
            canvas.DrawPath(brace,pen);
            canvas.DrawBitmap(label,x+(centerWidth-label.Width)/2f,y+braceHeight+gap);
            x+=centerWidth;
            if(right!=null)canvas.DrawBitmap(right,x,padding+(mainHeight-right.Height)/2f);
        }
        using var image=SKImage.FromBitmap(result);using var encoded=image.Encode(SKEncodedImageFormat.Png,100);
        return Picture(encoded.ToArray(),tex,420,150,0.36f);
    }

    private static string Ltr(string value) => "\u2066"+value+"\u2069";
    private static Part Equation(string tex)
    {
        tex=tex.Trim();
        if(tex.Length>1500 || tex.Length==0) throw new InvalidDataException("Unsupported equation size");
        if(PlainMath(tex) is string plain) return new Part(Ltr(plain));
        // Plain Arabic option text is shaped by the document text engine.
        if(!tex.Contains('\\') && Regex.IsMatch(tex,@"[\u0600-\u06FF]"))return new Part(tex);
        if(Underbrace(tex) is Part annotated)return annotated;
        // The bundled Arabic font does not cover ceiling glyphs. Typeset
        // balanced ceiling delimiters as math artwork, not as plain text.
        if(SimpleNotation(tex) is string notation && !notation.Contains('⌈') && !notation.Contains('⌉'))
            return new Part(Ltr(notation));
        var renderTex=Regex.Replace(tex,@"(?<!\\left)\\lceil(?![A-Za-z])",@"\left\lceil ",RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(250));
        renderTex=Regex.Replace(renderTex,@"(?<!\\right)\\rceil(?![A-Za-z])",@"\right\rceil ",RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(250));
        using var source=RenderMathBitmap(renderTex);
        // Keep black formulas legible even in viewers with dark mode.
        using var opaque=new SKBitmap(source.Width,source.Height);
        using(var canvas=new SKCanvas(opaque)){canvas.Clear(SKColors.White);canvas.DrawBitmap(source,0,0);}
        using var image=SKImage.FromBitmap(opaque);using var encoded=image.Encode(SKEncodedImageFormat.Png,100);
        return Picture(encoded.ToArray(),tex,420,150,0.36f);
    }
    private static string Unwrap(string token)
    {
        if(token.StartsWith("$$")&&token.EndsWith("$$"))return token[2..^2];
        if(token.StartsWith("$")&&token.EndsWith("$"))return token[1..^1];
        if((token.StartsWith(@"\(")&&token.EndsWith(@"\)"))||(token.StartsWith(@"\[")&&token.EndsWith(@"\]")))return token[2..^2];
        return token;
    }
    private static List<Part> Compose(ProblemDocument data,CancellationToken ct)
    {
        if(data.Question.Length>5000||data.Solution.Length>12000||data.Options.Length!=4)
            throw new InvalidDataException("Export exceeds document limits");
        var locale=data.EffectiveLocale;
        var ar=locale=="ar";
        var nl=locale=="nl";
        string T(string a,string e,string n)=>ar?a:nl?n:e;
        var items=new List<Part>{Picture(Resource("MathWorld.Brand.Logo.png"),"MathSuper",34,34,1),
            new(T("MathSuper — السؤال والحل","MathSuper — Question and solution","MathSuper — Vraag en oplossing"),Purple,true),
            new(data.Stage+"  •  "+data.Category+"  •  "+T("النقاط: ","Points: ",DutchSystemCopy.ExportLabel("points","Points")+": ")+data.Points.ToString(CultureInfo.InvariantCulture)),
            new(T("السؤال","Question","Vraag"),Purple,true)};
        void Rich(string value)
        {
            var line=new System.Text.StringBuilder();
            void Flush()
            {
                if(line.Length==0)return;
                var text=line.ToString().Trim();line.Clear();
                if(text.Length>0)items.Add(new Part(text));
            }
            foreach(var token in MathTokens.Split(value))
            {
                ct.ThrowIfCancellationRequested();
                if(items.Count>180)throw new InvalidDataException("Too many document elements");
                if(MathTokens.IsMatch(token))
                {
                    var tex=Unwrap(token);
                    if(PlainMath(tex) is string plain)
                    {
                        line.Append(Ltr(plain));
                    }
                    else
                    {
                        Flush();
                        items.Add(Equation(tex));
                    }
                }
                else
                {
                    var segments=token.Replace("\r\n","\n").Split('\n');
                    for(var i=0;i<segments.Length;i++)
                    {
                        if(i>0)Flush();
                        line.Append(segments[i]);
                    }
                }
            }
            Flush();
        }
        // The title is a list preview; the question is the authoritative
        // full prompt. Do not print the preview a second time.
        Rich(string.IsNullOrWhiteSpace(data.Question)?data.Title:data.Question);
        if(data.QuestionVisual is { } qv){items.Add(Picture(Convert.FromBase64String(qv.PngBase64),qv.AltText,420,220,1f));items.Add(new Part(qv.AltText));}
        if(data.Geometry is JsonElement scene)
        {
            var alt=data.GeometryAltText??(scene.TryGetProperty(ar?"altTextAr":"altTextEn",out var label)?label.GetString():null)??"";
            items.Add(Diagram(scene,alt));
            if(!string.IsNullOrWhiteSpace(alt))items.Add(new Part(alt));
        }
        items.Add(new(T("الخيارات","Options","Opties"),Purple,true));
        for(var i=0;i<data.Options.Length;i++)
        {
            var option=data.Options[i];
            items.Add(Equation(Unwrap(option.Latex.Trim())) with { OptionLabel=(i+1).ToString(CultureInfo.InvariantCulture)+".", Correct=option.Correct, Color=option.Correct?"15803D":"273345" });
        }
        items.Add(new(T("طريقة الحل","Solution","Oplossing"),Purple,true));Rich(data.Solution);
        if(data.SolutionVisual is { } sv){items.Add(Picture(Convert.FromBase64String(sv.PngBase64),sv.AltText,420,220,1f));items.Add(new Part(sv.AltText));}
        return items;
    }
    // Render exactly the same validated primitives as the learner diagram.
    private static Part Diagram(JsonElement scene,string alt)
    {
        float N(JsonElement e,string k)=>(float)e.GetProperty(k).GetDouble();
        var v=scene.GetProperty("viewport");var w=N(v,"width");var h=N(v,"height");
        var scale=Math.Min(1000/w,720/h);
        if(scale<=0 || !float.IsFinite(scale))throw new InvalidDataException("Invalid diagram");
        using var bmp=new SKBitmap(Math.Max(1,(int)Math.Ceiling(w*scale)),Math.Max(1,(int)Math.Ceiling(h*scale)));
        using var canvas=new SKCanvas(bmp);canvas.Clear(SKColors.White);canvas.Scale(scale);
        using var stroke=new SKPaint{Color=SKColors.Black,Style=SKPaintStyle.Stroke,StrokeWidth=2,IsAntialias=true,StrokeCap=SKStrokeCap.Round};
        using var fill=new SKPaint{Color=SKColors.Black,Style=SKPaintStyle.Fill,IsAntialias=true};
        using var fontStream=new MemoryStream(Resource("MathWorld.Brand.PdfArabicRegular.ttf"));
        using var font=SKTypeface.FromStream(fontStream);
        using var labels=new SKPaint{Color=SKColors.Black,IsAntialias=true,TextSize=14,Typeface=font};
        void Line(float x1,float y1,float x2,float y2,bool arrow=false)
        {
            canvas.DrawLine(x1,y1,x2,y2,stroke);
            if(!arrow)return;
            var a=Math.Atan2(y2-y1,x2-x1);
            foreach(var d in new[]{-.5,.5})
                canvas.DrawLine(x2,y2,x2-12*(float)Math.Cos(a+d),y2-12*(float)Math.Sin(a+d),stroke);
        }
        foreach(var o in scene.GetProperty("objects").EnumerateArray())
        {
            var type=o.GetProperty("type").GetString();float x=0,y=0;
            switch(type)
            {
                case "point": x=N(o,"x");y=N(o,"y");canvas.DrawCircle(x,y,3.5f,fill);break;
                case "circle": x=N(o,"cx");y=N(o,"cy");canvas.DrawCircle(x,y,N(o,"r"),stroke);break;
                case "segment":case "ray":case "vector":case "line":
                    x=N(o,"x1");y=N(o,"y1");Line(x,y,N(o,"x2"),N(o,"y2"),type!="segment");break;
                case "polygon":
                    using(var p=new SKPath())
                    {
                        var points=o.GetProperty("points").EnumerateArray().ToArray();x=N(points[0],"x");y=N(points[0],"y");p.MoveTo(x,y);
                        foreach(var pt in points.Skip(1))p.LineTo(N(pt,"x"),N(pt,"y"));
                        p.Close();canvas.DrawPath(p,stroke);
                    }
                    break;
                case "angle":
                    x=N(o,"cx");y=N(o,"cy");var r=N(o,"radius");
                    var start=N(o,"startDegrees");var end=N(o,"endDegrees");
                    canvas.DrawArc(new SKRect(x-r,y-r,x+r,y+r),-start,-(end-start),false,stroke);break;
                case "axes":
                    x=N(o,"originX");y=N(o,"originY");var xl=N(o,"xLength");var yl=N(o,"yLength");
                    Line(x-xl,y,x+xl,y,true);Line(x,y+yl,x,y-yl,true);break;
                default:throw new InvalidDataException("Unsupported diagram object");
            }
            if(type!="axes"&&o.TryGetProperty("label",out var label)&&!string.IsNullOrEmpty(label.GetString()))
                canvas.DrawText(label.GetString()!,x+7,y-8,labels);
        }
        using var image=SKImage.FromBitmap(bmp);using var png=image.Encode(SKEncodedImageFormat.Png,100);
        return Picture(png.ToArray(),alt,420,280,0.5f);
    }
    public static byte[] Create(ProblemDocument data,string format,CancellationToken ct)
    {
        var parts=Compose(data,ct);
        var locale=data.EffectiveLocale;
        ct.ThrowIfCancellationRequested();
        return format=="pdf"?Pdf(parts,locale):format=="docx"?Word(parts,locale):throw new InvalidDataException("Unsupported format");
    }
    private static byte[] Pdf(List<Part> parts,string locale)
    {
        var ar=locale=="ar";
        var nl=locale=="nl";
        var correctLabel=ar?"صحيحة":nl?DutchSystemCopy.ExportLabel("correct","Correct"):"Correct";
        PremiumAnalyticsPdfExporter.EnsureFontsInitialized();
        return Document.Create(doc=>doc.Page(page=>{
            page.Size(PageSizes.A4);page.Margin(32);
            page.DefaultTextStyle(t=>t.FontFamily("IBM Plex Sans Arabic").FontSize(11).FontColor("#273345"));
            var root=ar?page.Content().ContentFromRightToLeft():page.Content().ContentFromLeftToRight();
            root.Column(col=>{
                col.Spacing(3);
                foreach(var p in parts)
                {
                    if(p.OptionLabel is not null)
                    {
                        col.Item().Background(p.Correct?"#ECFDF5":"#F8FAFC")
                            .Border(1).BorderColor(p.Correct?"#86D9AB":"#E2E8F0").Padding(4).Row(row=>{
                            row.ConstantItem(24).AlignMiddle().Text(p.OptionLabel).Bold().FontColor("#"+p.Color);
                            if(p.Png is not null)row.RelativeItem().AlignMiddle().Width(Math.Min(p.Width,300)).Height(p.Height).Image(p.Png).FitArea();
                            else row.RelativeItem().AlignMiddle().Text(p.Text).FontColor("#"+p.Color);
                            if(p.Correct)row.AutoItem().AlignMiddle().Text(correctLabel).FontSize(10).Bold().FontColor("#15803D");
                        });
                    }
                    else if(p.Png is not null)col.Item().AlignCenter().Width(p.Width).Height(p.Height).Image(p.Png).FitArea();
                    else if(p.Heading)col.Item().PaddingTop(4).Text(p.Text).Bold().FontSize(13).FontColor("#"+p.Color);
                    else col.Item().Text(p.Text).FontColor("#"+p.Color);
                }
            });
            page.Footer().BorderTop(1).BorderColor("#5C24FF").PaddingTop(5).Row(row=>{
                row.RelativeItem().Text("MathSuper").FontColor("#5C24FF").Bold();
                row.RelativeItem().AlignRight().Text(t=>{t.CurrentPageNumber();t.Span(" / ");t.TotalPages();});
            });
        })).GeneratePdf();
    }
    // A real OOXML package with image relationships, bidi paragraphs and editable text.
    private static byte[] Word(List<Part> parts,string locale)
    {
        var ar=locale=="ar";
        var nl=locale=="nl";
        var langTag=ar?"ar":nl?"nl-NL":"en-US";
        var correctLabel=ar?"  صحيحة":nl?"  "+DutchSystemCopy.ExportLabel("correct","Correct"):"  Correct";
        XNamespace w="http://schemas.openxmlformats.org/wordprocessingml/2006/main",
            r="http://schemas.openxmlformats.org/officeDocument/2006/relationships",
            rel="http://schemas.openxmlformats.org/package/2006/relationships",
            ct="http://schemas.openxmlformats.org/package/2006/content-types",
            wp="http://schemas.openxmlformats.org/drawingml/2006/wordprocessingDrawing",
            a="http://schemas.openxmlformats.org/drawingml/2006/main",
            pic="http://schemas.openxmlformats.org/drawingml/2006/picture";
        using var buffer=new MemoryStream();
        using(var zip=new ZipArchive(buffer,ZipArchiveMode.Create,true))
        {
            void Xml(string path,XElement xml){using var stream=zip.CreateEntry(path).Open();new XDocument(xml).Save(stream);}
            var relationships=new XElement(rel+"Relationships");
            var body=new XElement(w+"body");var n=0;
            foreach(var p in parts)
            {
                var props=new XElement(w+"pPr",
                    p.OptionLabel!=null?new XElement(w+"shd",new XAttribute(w+"fill",p.Correct?"ECFDF5":"F8FAFC")):null,
                    ar&&Regex.IsMatch(p.Text,@"[\u0600-\u06FF]")?new XElement(w+"bidi"):null,
                    new XElement(w+"spacing",new XAttribute(w+"after","50")),
                    new XElement(w+"jc",new XAttribute(w+"val",p.Png!=null&&p.OptionLabel==null?"center":ar?"right":"left")));
                if(p.Heading)props.AddFirst(new XElement(w+"keepNext"));
                var paragraph=new XElement(w+"p",props);
                if(p.OptionLabel!=null)paragraph.Add(new XElement(w+"r",new XElement(w+"rPr",new XElement(w+"b"),new XElement(w+"color",new XAttribute(w+"val",p.Color))),new XElement(w+"t",new XAttribute(XNamespace.Xml+"space","preserve"),p.OptionLabel+" ")));
                if(p.Png is null)
                {
                    var sz=p.Heading?"26":"22";
                    paragraph.Add(new XElement(w+"r",new XElement(w+"rPr",
                        new XElement(w+"rFonts",new XAttribute(w+"ascii","Arial"),new XAttribute(w+"hAnsi","Arial"),new XAttribute(w+"cs","Arial")),
                        p.Heading?new XElement(w+"b"):null,p.Heading?new XElement(w+"bCs"):null,
                        new XElement(w+"color",new XAttribute(w+"val",p.Color)),
                        new XElement(w+"sz",new XAttribute(w+"val",sz)),new XElement(w+"szCs",new XAttribute(w+"val",sz)),
                        ar&&Regex.IsMatch(p.Text,@"[\u0600-\u06FF]")?new XElement(w+"rtl"):null,
                        new XElement(w+"lang",new XAttribute(w+"val",langTag),new XAttribute(w+"bidi",langTag))),
                        new XElement(w+"t",new XAttribute(XNamespace.Xml+"space","preserve"),p.Text)));
                }
                else
                {
                    n++;var id="rId"+n;var name="image"+n+".png";
                    using(var stream=zip.CreateEntry("word/media/"+name).Open())stream.Write(p.Png);
                    relationships.Add(new XElement(rel+"Relationship",new XAttribute("Id",id),
                        new XAttribute("Type",r.NamespaceName+"/image"),new XAttribute("Target","media/"+name)));
                    var cx=(long)(p.Width*12700);var cy=(long)(p.Height*12700);
                    XElement Extent(XNamespace ns,string tag)=>new(ns+tag,new XAttribute("cx",cx),new XAttribute("cy",cy));
                    var picture=new XElement(pic+"pic",
                        new XElement(pic+"nvPicPr",new XElement(pic+"cNvPr",new XAttribute("id",n),new XAttribute("name",name)),new XElement(pic+"cNvPicPr")),
                        new XElement(pic+"blipFill",new XElement(a+"blip",new XAttribute(r+"embed",id)),new XElement(a+"stretch",new XElement(a+"fillRect"))),
                        new XElement(pic+"spPr",new XElement(a+"xfrm",new XElement(a+"off",new XAttribute("x",0),new XAttribute("y",0)),Extent(a,"ext")),
                            new XElement(a+"prstGeom",new XAttribute("prst","rect"),new XElement(a+"avLst"))));
                    paragraph.Add(new XElement(w+"r",new XElement(w+"drawing",new XElement(wp+"inline",
                        Extent(wp,"extent"),new XElement(wp+"docPr",new XAttribute("id",n),new XAttribute("name",name),new XAttribute("descr",p.Text)),
                        new XElement(a+"graphic",new XElement(a+"graphicData",new XAttribute("uri",pic.NamespaceName),picture))))));
                }
                if(p.Correct)paragraph.Add(new XElement(w+"r",new XElement(w+"rPr",new XElement(w+"b"),new XElement(w+"color",new XAttribute(w+"val","15803D"))),new XElement(w+"t",new XAttribute(XNamespace.Xml+"space","preserve"),correctLabel)));
                body.Add(paragraph);
            }
            body.Add(new XElement(w+"sectPr",new XElement(w+"pgSz",new XAttribute(w+"w",11906),new XAttribute(w+"h",16838)),
                new XElement(w+"pgMar",new XAttribute(w+"top",900),new XAttribute(w+"bottom",900),new XAttribute(w+"left",900),new XAttribute(w+"right",900),new XAttribute(w+"header",400),new XAttribute(w+"footer",400),new XAttribute(w+"gutter",0)),
                ar?new XElement(w+"bidi"):null));
            Xml("word/document.xml",new XElement(w+"document",new XAttribute(XNamespace.Xmlns+"w",w),new XAttribute(XNamespace.Xmlns+"r",r),body));
            Xml("word/_rels/document.xml.rels",relationships);
            Xml("_rels/.rels",new XElement(rel+"Relationships",new XElement(rel+"Relationship",new XAttribute("Id","rId1"),new XAttribute("Type",r.NamespaceName+"/officeDocument"),new XAttribute("Target","word/document.xml"))));
            Xml("[Content_Types].xml",new XElement(ct+"Types",
                new XElement(ct+"Default",new XAttribute("Extension","rels"),new XAttribute("ContentType","application/vnd.openxmlformats-package.relationships+xml")),
                new XElement(ct+"Default",new XAttribute("Extension","xml"),new XAttribute("ContentType","application/xml")),
                new XElement(ct+"Default",new XAttribute("Extension","png"),new XAttribute("ContentType","image/png")),
                new XElement(ct+"Override",new XAttribute("PartName","/word/document.xml"),new XAttribute("ContentType","application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml"))));
        }
        return buffer.ToArray();
    }
}
