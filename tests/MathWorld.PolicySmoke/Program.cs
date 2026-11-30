using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;
using MathWorldAPI.Controllers;
using MathWorldAPI.Models;
using System.Text.Json;
using MathWorldAPI.Services;
using MathWorldAPI.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;

// Opt-in local audit; the default CI path remains synthetic and offline.
if (args.Length == 1 && args[0] == "--audit-bank-exports")
{
    Environment.ExitCode = await BankExportAudit.RunAsync();
    return;
}

static void Assert(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}

// Real single-question exports in both languages, including literal math
// and editable text. Verify file structure, not just a successful HTTP call.
foreach(var arabic in new[]{false,true})
{
    var sample=new ProblemDocument(arabic?"قيمة القوة":"Evaluate the power",
        arabic?"ما قيمة $2³$؟":"What is $2³$?",
        arabic?"نحسب $2³ = 8$.":"Compute $2³ = 8$.",
        arabic?"المرحلة":"Stage",arabic?"الأسس":"Powers",10,
        new[]{new ProblemDocumentOption("8",true),new ProblemDocumentOption("2²",false),
            new ProblemDocumentOption("2⁴",false),new ProblemDocumentOption("2⁵",false)},null,arabic);
    var questionPdf=ProblemDocumentExporter.Create(sample,"pdf",CancellationToken.None);
    Assert(questionPdf.Length>1000 && Encoding.ASCII.GetString(questionPdf,0,5)=="%PDF-",
        "Single-question export must be a real PDF.");
    var questionWord=ProblemDocumentExporter.Create(sample,"docx",CancellationToken.None);
    using var wordZip=new ZipArchive(new MemoryStream(questionWord),ZipArchiveMode.Read);
    var entry=wordZip.GetEntry("word/document.xml") ?? throw new InvalidOperationException("Missing Word document");
    using var wordStream=entry.Open();
    var xml=XDocument.Load(wordStream);
    Assert(xml.Root?.Value.Contains("2³")==true,"Literal exponent must remain exact in the editable Word file.");
    Assert(wordZip.GetEntry("[Content_Types].xml")!=null,"Word package must have content types.");
}
Console.WriteLine("PASS: bilingual single-question PDF and Word with literal Unicode math.");
 
// Regression for live problem 209: the real Euclidean algorithm uses \gcd,
// \bmod and \quad. Both languages must export every expression successfully.
foreach(var arabic in new[]{false,true})
{
    var sample=new ProblemDocument(
        arabic?"القاسم المشترك الأكبر":"Greatest common divisor",
        arabic?"أوجد القاسم المشترك الأكبر لـ6 و10.":"Find gcd(6,10).",
        (arabic?"نستعمل خوارزمية إقليدس.":"Use Euclid's algorithm.")+"\n\n"+
        @"$\gcd(a,b)=\gcd(b,a\bmod b)$"+"\n\n"+
        @"$10=1\times6+4,\quad 6=1\times4+2,\quad 4=2\times2+0$"+"\n\n"+
        @"$6\div2=3,\quad 10\div2=5$",
        arabic?"السابع":"Grade 7",arabic?"نظرية الأعداد":"Number theory",10,
        new[]{new ProblemDocumentOption("5",false),new ProblemDocumentOption("0",false),
            new ProblemDocumentOption("2",true),new ProblemDocumentOption("3",false)},null,arabic);
    var pdf=ProblemDocumentExporter.Create(sample,"pdf",CancellationToken.None);
    Assert(pdf.Length>1000&&Encoding.ASCII.GetString(pdf,0,5)=="%PDF-","Euclidean algorithm PDF must render.");
    var word=ProblemDocumentExporter.Create(sample,"docx",CancellationToken.None);
    using var zip=new ZipArchive(new MemoryStream(word),ZipArchiveMode.Read);
    using var stream=zip.GetEntry("word/document.xml")!.Open();
    var value=XDocument.Load(stream).Root!.Value;
    Assert(value.Contains("gcd(a,b)")&&value.Contains("mod")&&value.Contains("4=2×2+0")&&value.Contains("10÷2=5"),
        "Euclidean algorithm Word must preserve the complete mathematical solution.");
}
Console.WriteLine("PASS: live Euclidean algorithm export regression in Arabic and English.");

// Representative syntax families from the bank, using synthetic equations
// instead of persisting the production question bank in the repository.
var mathExportCases=new (string Family,string Math)[]{
    ("fraction", @"\frac{3}{4}+\frac{1}{2}"),
    ("text-fraction", @"S-\tfrac12 S=4"),
    ("radical", @"\sqrt{9}+\sqrt[3]{8}"),
    ("matrix", @"\begin{pmatrix}4&2\\1&5\end{pmatrix}"),
    ("array", @"\begin{array}{cc}1&2\\3&4\end{array}"),
    ("cases", @"f(x)=\begin{cases}x&x>0\\0&x\le0\end{cases}"),
    ("double-integral", @"\iint_R xy \, dA"),
    ("integral", @"\int_0^1 x^2\,dx"),
    ("limit", @"\lim_{x\to0}\frac{\sin x}{x}"),
    ("implication", @"x>2,\ x\le7\implies2<x\le7"),
    ("ceil", @"\lceil13/12\rceil=2"),
    ("floor", @"n=\left\lfloor\frac{M}{m}\right\rfloor"),
    ("long-arrow", @"|x-a|=d\quad\Longrightarrow\quad x=a\pm d"),
    ("norm", @"D_u f=\nabla f\cdot(v/\lVert v\rVert)"),
    ("blackboard", @"\mathbb{R}^2"),
    ("bold-vector", @"\mathbf a\cdot\mathbf b=a_xb_x+a_yb_y"),
    ("negated-relation", @"4\ge4,\quad3\not\ge4"),
    ("operator", @"\operatorname{mode}=4"),
    ("directed-vector", @"\overrightarrow{AB}=(x_B-x_A,y_B-y_A)"),
    ("modulo", @"p_j=6j\pmod{18}"),
    ("text", @"\text{C}"),
    ("underbrace", @"ab=\underbrace{a+\cdots+a}_{b\text{ terms}}"),
    ("underbrace-power", @"a^n=\underbrace{a\cdot a\cdots a}_{n\text{ factors}}"),
    ("empty-set", @"\varnothing"),
    ("hat", @"\widehat S=200+300"),
    ("sets", @"A\cap B\subseteq A\cup B"),
    ("sum", @"\sum_{k=1}^{n}k=\frac{n(n+1)}2"),
    ("binomial", @"\binom{5}{2}"),
    ("logic", @"p\land\neg q\lor r"),
    ("partial", @"\frac{\partial f}{\partial x}"),
    ("log", @"\log_2 8=3"),
    ("determinant", @"\det(A)=0"),
    ("trig", @"\sin^2\theta+\cos^2\theta=1")
};
var exportFailures=new List<string>();
foreach(var (family,expression) in mathExportCases)
foreach(var ar in new[]{true,false})
foreach(var format in new[]{"pdf","docx"})
{
    try
    {
        var sample=new ProblemDocument(ar?"اختبار الصيغة":"Formula test",
            ar?"اقرأ التعبير الرياضي.":"Read the expression.",
            "$"+expression+"$",ar?"مرحلة":"Stage",ar?"فئة":"Topic",10,
            new[]{new ProblemDocumentOption("1",true),new ProblemDocumentOption("2",false),
                new ProblemDocumentOption("3",false),new ProblemDocumentOption("4",false)},null,ar);
        var bytes=ProblemDocumentExporter.Create(sample,format,CancellationToken.None);
        Assert(bytes.Length>100,"Document is empty.");
        if(format=="pdf") Assert(Encoding.ASCII.GetString(bytes,0,5)=="%PDF-","PDF signature invalid.");
        else
        {
            using var zip=new ZipArchive(new MemoryStream(bytes),ZipArchiveMode.Read);
            using var input=zip.GetEntry("word/document.xml")!.Open();
            var exportedXml=XDocument.Load(input);
            Assert(exportedXml.Root!=null,"Word document invalid.");
            if(family.StartsWith("underbrace",StringComparison.Ordinal))
            {
                Assert(zip.Entries.Count(e=>e.FullName.StartsWith("word/media/",StringComparison.Ordinal))>=2,
                    "Annotated equation must be rendered as an image in addition to the logo.");
            }
            if(family=="ceil")
                Assert(exportedXml.Descendants().Attributes("descr").Any(a=>a.Value==expression)
                    &&zip.Entries.Count(e=>e.FullName.StartsWith("word/media/",StringComparison.Ordinal))>=2,
                    "Ceiling notation must be preserved as mathematical artwork with source alt text.");
            if(family=="trig")
                Assert(exportedXml.Root!.Value.Contains("sin² θ+cos² θ=1"),"Trigonometric identity must be preserved.");
        }
    }
    catch(Exception ex)
    {
        exportFailures.Add(family+"/"+(ar?"ar":"en")+"/"+format+": "+ex.GetType().Name);
    }
}
foreach(var failure in exportFailures) Console.Error.WriteLine("EXPORT FAILED: "+failure);
Assert(exportFailures.Count==0,"One or more representative math export cases failed.");
Console.WriteLine($"PASS: {mathExportCases.Length*4} representative bilingual PDF and Word export cases.");



// A DB outage must not masquerade as a content/revision conflict.
Assert(GlobalExceptionMiddleware.IsDatabaseUnavailable(
    new Microsoft.EntityFrameworkCore.DbUpdateException("write outcome unknown",
        new Npgsql.NpgsqlException("connection lost", new TimeoutException()))),
    "Wrapped database connection timeouts must be reported as unavailable.");
Assert(GlobalExceptionMiddleware.IsDatabaseUnavailable(
    new Npgsql.PostgresException("connection failed","ERROR","ERROR","08006")),
    "Connection SQLSTATE must be unavailable.");
Assert(!GlobalExceptionMiddleware.IsDatabaseUnavailable(
    new Npgsql.PostgresException("duplicate key","ERROR","ERROR","23505")),
    "Unique constraint violations must not be treated as temporary outages.");
Assert(!GlobalExceptionMiddleware.IsDatabaseUnavailable(new TimeoutException()),
    "An unrelated timeout must not be classified as a database outage.");

// R1 account foundation: the legacy role wire contract must remain stable
// until all clients, endpoints and persisted permissions are ready.
Assert(AccountRolePolicy.IsSupportedSessionRole("Admin") &&
       AccountRolePolicy.IsSupportedSessionRole("Student"),
    "Existing Admin and Student sessions must remain supported.");
foreach (var unsupportedRole in new string?[] { null, "", "admin", "SuperAdmin", "Owner", " Admin" })
    Assert(!AccountRolePolicy.IsSupportedSessionRole(unsupportedRole),
        "Unmigrated or malformed roles must fail closed.");
Assert(AccountRolePolicy.NormalizeExistingRegistrationRole("Admin") == "Admin" &&
       AccountRolePolicy.NormalizeExistingRegistrationRole("admin") == "Admin",
    "Existing trusted Admin creation behavior must remain unchanged.");
foreach (var requestedRole in new[] { "Student", "Supervisor", "SuperAdmin", "Owner", "" })
    Assert(AccountRolePolicy.NormalizeExistingRegistrationRole(requestedRole) == "Student",
        "New or unknown roles must not elevate existing registration.");
Assert(AccountRolePolicy.IsSupportedSessionRole("Supervisor"), "Managed supervisor role recognized.");
Assert(AccountRolePolicy.ValidStaffPermissions(0) && AccountRolePolicy.ValidStaffPermissions(1) &&
       AccountRolePolicy.ValidStaffPermissions(3) && !AccountRolePolicy.ValidStaffPermissions(2) &&
       AccountRolePolicy.ValidStaffPermissions(4) && AccountRolePolicy.ValidStaffPermissions(12) &&
       AccountRolePolicy.ValidStaffPermissions(31) && !AccountRolePolicy.ValidStaffPermissions(8) &&
       !AccountRolePolicy.ValidStaffPermissions(32) && !AccountRolePolicy.ValidStaffPermissions(-1),
       "Explicit staff permission mask; submit requires edit and activity requires student access.");
Assert(!AccountRolePolicy.HasStaffPermission(3,AccountRolePolicy.ViewStudents),"Default supervisor cannot view students.");
Assert(AccountRolePolicy.HasStaffPermission(12,AccountRolePolicy.ViewStudentActivity),"Explicit student activity permission.");
Assert(!AccountRolePolicy.HasStaffPermission(4,AccountRolePolicy.ViewStudentActivity),"Student list alone does not permit activity.");
Assert(!AccountRolePolicy.HasStaffPermission(3,AccountRolePolicy.ViewReports),"Default supervisor cannot view reports.");
Console.WriteLine("PASS: existing roles and bounded staff permissions.");
Assert(StudentOnboardingPolicy.Next(true,false,true,false,true,false)=="VerifyEmail","Verification first.");
Assert(StudentOnboardingPolicy.Next(true,true,true,false,true,false)=="SelectStage","Stage before track.");
Assert(StudentOnboardingPolicy.Next(true,true,true,true,true,false)=="SelectTrack","Track mandatory.");
Assert(StudentOnboardingPolicy.Next(true,true,true,true,true,true)=="Complete","Complete only after all requirements.");
Assert(!StudentOnboardingPolicy.Allows("VerifyEmail","PUT","/api/users/learning-track"),"Unverified student cannot select track.");
Assert(StudentOnboardingPolicy.Allows("VerifyEmail","POST","/api/auth/email-verification/request"),"Resend remains possible.");
Assert(StudentOnboardingPolicy.Allows("VerifyEmail","GET","/api/config/features"),"Public client configuration remains accessible during onboarding.");
Assert(!StudentOnboardingPolicy.Allows("SelectTrack","POST","/api/users/favorite/toggle"),"Incomplete student cannot practice.");
Assert(StudentOnboardingPolicy.Allows("SelectTrack","PUT","/api/users/learning-track"),"Track selection remains possible.");


// Missing legacy claims map to version zero only. The database comparison
// then rejects old tokens as soon as the stored account version increases.
Assert(SessionVersionPolicy.TryReadVersion(Array.Empty<string>(), out var legacyVersion) &&
       legacyVersion == 0, "Legacy sessions must retain version zero during migration.");
Assert(SessionVersionPolicy.TryReadVersion(new[] { "1" }, out var currentVersion) &&
       currentVersion == 1, "Explicit version must be read correctly.");
foreach (var invalid in new[] { "", "-1", "+1", "01", " 1", "1 ", "2147483648", "bad" })
    Assert(!SessionVersionPolicy.TryReadVersion(new[] { invalid }, out _),
        "Malformed session version must be rejected.");
Assert(!SessionVersionPolicy.TryReadVersion(new[] { "1", "1" }, out _),
    "Duplicate session version claims must fail closed.");
Assert(SessionVersionPolicy.FormatVersion(42) == "42", "Version claim must be canonical.");
Console.WriteLine("PASS: versioned session claim compatibility and validation.");

Assert(AccountPasswordService.IsValidNewPassword("A-long-password-123"), "Long password accepted.");
Assert(!AccountPasswordService.IsValidNewPassword("too-short"), "Short password rejected.");
Assert(!AccountPasswordService.IsValidNewPassword(new string('ش', 37)), "BCrypt byte boundary must be enforced.");
Assert(!AccountPasswordService.IsValidNewPassword("valid-length\0bad"), "Control characters rejected.");
Assert(AccountPasswordService.IsValidNewPassword(new string('ش', 36)), "Exact 72-byte boundary accepted.");
Console.WriteLine("PASS: password length and BCrypt byte-boundary policy.");

var brandOrigin = PlatformBrandService.DefaultOrigin;
var sampleBrand = new PlatformBrandProfile
{
    LogoUrl = brandOrigin + "/mathworld-mark-transparent-v3.png",
    SocialLinks = new[] {
        new PlatformSocialLink { Platform = "test", LabelAr = "اختبار", LabelEn = "Test", Url = "", IsEnabled = false }
    }
};
Assert(PlatformBrandService.Validate(sampleBrand, brandOrigin), "Disabled empty social links are allowed.");
Assert(!PlatformBrandService.Validate(sampleBrand with { LogoUrl = "https://evil.example/logo.png" }, brandOrigin), "External logo rejected.");
Assert(!PlatformBrandService.IsSafeHttpsUrl("javascript:alert(1)"), "Unsafe URI scheme rejected.");
Assert(!PlatformBrandService.IsSafeHttpsUrl("https://trusted.example@evil.example/"), "URI userinfo rejected.");
var mail = MathWorldEmailLayout.Render(new PlatformBrandView(0, brandOrigin, sampleBrand), "ar",
    "عنوان <script>", "نص <img>", "تابع", brandOrigin + "/ar/login");
Assert(mail.Html.Contains("dir=\"rtl\"") && mail.Html.Contains("&lt;script&gt;") &&
       !mail.Html.Contains("<script>") && !mail.Html.Contains("href=\"\"") &&
       mail.PlainText.Contains(brandOrigin + "/ar/login"), "Safe RTL email layout and plain-text fallback.");
var enMail = MathWorldEmailLayout.Render(new PlatformBrandView(0, brandOrigin, sampleBrand), "en", "Title", "Message");
Assert(enMail.Html.Contains("dir=\"ltr\""), "English layout must be LTR.");
try
{
    MathWorldEmailLayout.Render(new PlatformBrandView(0, brandOrigin, sampleBrand), "en", "Title", "Body", "Open", "https://evil.example/reset");
    throw new InvalidOperationException("External reset link accepted.");
}
catch (ArgumentException) { }
var socialBrand = sampleBrand with { SocialLinks = new[] {
    new PlatformSocialLink { Platform = "youtube", LabelAr = "يوتيوب", LabelEn = "YouTube", Url = "https://youtube.example/mathworld", IsEnabled = true, DisplayOrder = 2 },
    new PlatformSocialLink { Platform = "facebook", LabelAr = "فيسبوك", LabelEn = "Facebook", Url = "https://facebook.example/mathworld", IsEnabled = true, DisplayOrder = 1 },
    new PlatformSocialLink { Platform = "instagram", LabelAr = "انستغرام", LabelEn = "Instagram", Url = "https://disabled.example/hidden", IsEnabled = false },
    new PlatformSocialLink { Platform = "unsafe", LabelAr = "غير آمن", LabelEn = "Unsafe", Url = "javascript:alert(1)", IsEnabled = true }
} };
foreach (var locale in new[] { "ar", "en" })
{
    var socialMail = MathWorldEmailLayout.Render(new PlatformBrandView(0, brandOrigin, socialBrand), locale, "Title", "Body");
    Assert(socialMail.Html.Contains("href=\"https://facebook.example/mathworld\"") &&
        socialMail.Html.Contains("href=\"https://youtube.example/mathworld\"") &&
        socialMail.Html.IndexOf("facebook.example", StringComparison.Ordinal) < socialMail.Html.IndexOf("youtube.example", StringComparison.Ordinal) &&
        socialMail.PlainText.Contains("https://youtube.example/mathworld") &&
        !socialMail.Html.Contains("disabled.example") && !socialMail.PlainText.Contains("disabled.example") &&
        !socialMail.Html.Contains("javascript:") && !socialMail.PlainText.Contains("javascript:"),
        "Only enabled safe social links appear in configured order and plain-text fallback.");
    Assert(socialMail.Html.Contains(locale == "ar" ? "text-align:right" : "text-align:left"), "Explicit email content alignment.");
    Assert(socialMail.Html.Contains(brandOrigin + "/email-social/facebook.png") &&
           socialMail.Html.Contains(brandOrigin + "/email-social/youtube.png") &&
           socialMail.Html.Contains("border:1px solid #9ca3af"),
           "Email social controls share the neutral bordered icon design.");
    foreach(var key in EmailTemplateSamples.Keys)
    {
        var preview=EmailTemplateSamples.Render(new PlatformBrandView(0,brandOrigin,socialBrand),locale,key,false);
        Assert(preview.Html.Contains(brandOrigin + "/email-social/youtube.png") &&
               preview.Html.Contains(locale=="ar"?"dir=\"rtl\"":"dir=\"ltr\"") &&
               preview.Html.Contains("name=\"viewport\"") &&
               preview.PlainText.Contains("https://youtube.example/mathworld"),
               "Every email preview uses the shared responsive bilingual layout.");
    }
}
Assert(!mail.Html.Contains("تابعونا على مواقع التواصل الاجتماعي"), "No social heading for empty enabled list.");
Console.WriteLine("PASS: centralized brand validation, safe bilingual email layout and official action links.");

Assert(RecoveryTokenCodec.Hash(new string('a', 64))?.Length == 64, "Canonical recovery hash.");
Assert(RecoveryTokenCodec.Hash(new string('A', 64)) is null &&
       RecoveryTokenCodec.Hash("invalid") is null, "Noncanonical tokens rejected.");
Console.WriteLine("PASS: recovery token format and digest policy.");

var recoveryConfig=new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>{
    ["MathWorldRecovery:Enabled"]="true",
    ["MathWorldRecovery:TokenKey"]=Convert.ToBase64String(new byte[32]),
    ["MathWorldEmail:Brevo:Enabled"]="true",
    ["MathWorldEmail:Brevo:ApiKey"]="test-only",
    ["MathWorldEmail:Brevo:From"]="ci@example.test",
    ["MathWorldEmail:Brevo:Mode"]="test"
}).Build();
var recoveryTransport=new BrevoEmailTransport(recoveryConfig,null!);
var recoveryService=new PasswordRecoveryService(null!,recoveryConfig,recoveryTransport,null!,null!);
Assert(recoveryService.Enabled&&!recoveryService.CanIssue,"No worker means no new recovery grants by default.");
recoveryConfig["MathWorldRecovery:AllowOfflineTestQueue"]="true";
Assert(recoveryService.CanIssue,"Explicit test-only offline queue is available to isolated CI.");
recoveryConfig["MathWorldEmail:Brevo:Mode"]="live";
Assert(!recoveryService.CanIssue,"Offline test flag cannot enable live grants.");
recoveryConfig["MathWorldEmail:OutboxEnabled"]="true";
Assert(recoveryService.CanIssue,"Configured live worker allows issuance.");
Console.WriteLine("PASS: recovery issuance is fail-closed without worker; offline bypass restricted to test mode.");

// Gmail sends only through its own explicit configuration, never falls back.
var gmailConfig=new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>{
    ["MathWorldEmail:Provider"]="Gmail",["MathWorldEmail:Gmail:Enabled"]="true",
    ["MathWorldEmail:Gmail:ClientId"]="mock-id",["MathWorldEmail:Gmail:ClientSecret"]="mock-secret",
    ["MathWorldEmail:Gmail:From"]="sender@example.test",["MathWorldEmail:Gmail:Mode"]="test",
    ["MathWorldEmail:Gmail:TestRecipients"]="recipient@example.test",
    ["MathWorldEmail:Brevo:Enabled"]="true",["MathWorldEmail:Brevo:ApiKey"]="must-not-fallback"
}).Build();
var gmailFactory=new GmailMockFactory();
var gmailTransport=new BrevoEmailTransport(gmailConfig,gmailFactory);
var gmailItem=new EmailOutboxItem{Id=Guid.NewGuid(),Recipient="recipient@example.test"};
Assert(!gmailTransport.IsConfigured,"Missing Gmail refresh token must not fall back.");
gmailConfig["MathWorldEmail:Gmail:RefreshToken"]="mock-refresh";
Assert(gmailTransport.IsConfigured&&gmailTransport.AllowsRecipient(gmailItem.Recipient)&&!gmailTransport.AllowsRecipient("other@example.test"),"Gmail test recipient boundary.");
Assert((await gmailTransport.SendAsync(gmailItem,mail,default)).State=="Accepted"&&gmailFactory.TokenCalls==1&&gmailFactory.SendCalls==1,"Gmail OAuth and MIME send.");
Assert(gmailFactory.Mime.Contains("From: MathSuper <sender@example.test>")&&gmailFactory.Mime.Contains("To: recipient@example.test")&&gmailFactory.Mime.Contains("multipart/alternative")&&gmailFactory.Mime.Contains("=?UTF-8?B?"),"MIME headers and bilingual subject.");
Assert(gmailFactory.Mime.Contains(Convert.ToBase64String(Encoding.UTF8.GetBytes(mail.Html),Base64FormattingOptions.InsertLineBreaks)),"HTML body preserved.");
gmailFactory.TokenStatus=System.Net.HttpStatusCode.BadRequest;
Assert((await gmailTransport.SendAsync(gmailItem,mail,default)).State=="Failed"&&gmailFactory.SendCalls==1,"Token rejection must not send.");
gmailFactory.TokenStatus=System.Net.HttpStatusCode.OK;gmailFactory.SendStatus=System.Net.HttpStatusCode.TooManyRequests;
Assert((await gmailTransport.SendAsync(gmailItem,mail,default)).State=="Retry","Explicit quota rejection uses bounded retry.");
gmailFactory.SendStatus=System.Net.HttpStatusCode.InternalServerError;
Assert((await gmailTransport.SendAsync(gmailItem,mail,default)).State=="Unknown","Ambiguous message failure cannot automatically retry.");
gmailConfig["MathWorldEmail:Gmail:Mode"]="live";
Assert(gmailTransport.AllowsRecipient("other@example.test"),"Explicit live mode allows different recipients.");
gmailConfig["MathWorldEmail:Provider"]="unsupported";
Assert(!gmailTransport.IsConfigured,"Unknown provider fails closed.");
Console.WriteLine("PASS: Gmail send-only OAuth, explicit recipient policy, MIME and safe delivery outcomes.");

// A different numeric substitution must trigger review as the same
// template family, while stage and topic boundaries remain distinct.
var familyOne = CurriculumContentQuality.FamilyKey(
    1, 2, "حل س + 7 = 15", "Solve x + 7 = 15");
var familyTwo = CurriculumContentQuality.FamilyKey(
    1, 2, "حل س + 9 = 18", "Solve x + 9 = 18");
var otherCategory = CurriculumContentQuality.FamilyKey(
    1, 3, "حل س + 9 = 18", "Solve x + 9 = 18");
Assert(familyOne == familyTwo, "Numeric-only variants must be reviewed together.");
Assert(familyOne != otherCategory,
    "Distinct primary mathematics topics must not share family identities.");
Assert(CurriculumContentQuality.TemplateSignature("  نَظَرية 21  ").Contains("#"),
    "Unicode-compatible numeral recognition must be preserved.");
Console.WriteLine("PASS: editorial template signatures flag numeric variants and keep category scope.");

var categories = new[]
{
    new Category { Id = 4, StageId = 1, Order = 3 },
    new Category { Id = 2, StageId = 1, Order = 1 },
    new Category { Id = 3, StageId = 1, Order = 2 }
};
var defaults = CategoryAccessPolicy.ResolveFreeCategoryIds(categories);
Assert(defaults.SequenceEqual(new[] { 2, 3 }), "Default Free categories must follow editorial order.");
var configured = CategoryAccessPolicy.ResolveFreeCategoryIds(categories, new[] { 4, 2 });
Assert(configured.SequenceEqual(new[] { 4, 2 }), "Configured Free categories must be respected.");

try
{
    CategoryAccessPolicy.ResolveFreeCategoryIds(categories, new[] { 2, 999 });
    throw new InvalidOperationException("Invalid category configuration was accepted.");
}
catch (ArgumentException) { }

try
{
    CategoryAccessPolicy.ResolveFreeCategoryIds(
        categories.Concat(new[] { new Category { Id = 8, StageId = 2 } }));
    throw new InvalidOperationException("Mixed educational stages were accepted.");
}
catch (ArgumentException) { }

foreach (var invalid in new[] { Array.Empty<int>(), new[] { 2, 2 }, new[] { 2 } })
{
    try
    {
        CategoryAccessPolicy.ResolveFreeCategoryIds(categories, invalid);
        throw new InvalidOperationException("Malformed explicit Free configuration was accepted.");
    }
    catch (ArgumentException) { }
}

Assert(CategoryAccessPolicy.ResolveFreeCategoryIds(Array.Empty<Category>()).Count == 0,
    "Empty stage must have no unlocked categories.");
Assert(CategoryAccessPolicy.IsValidGroupSize(10) &&
       CategoryAccessPolicy.IsValidGroupSize(20) &&
       !CategoryAccessPolicy.IsValidGroupSize(0) &&
       !CategoryAccessPolicy.IsValidGroupSize(-1),
       "Journey group size must be positive and configurable.");

var freeStudent = new AppUser { Role = "Student", IsActive = true, SubscriptionType = "Free" };
var premiumStudent = new AppUser { Role = "Student", IsActive = true, SubscriptionType = "Premium" };
var expiredPremium = new AppUser
{
    Role = "Student", IsActive = true, SubscriptionType = "Premium",
    PremiumExpiresAtUtc = DateTime.UtcNow.AddDays(-1)
};
var inactivePremium = new AppUser { Role = "Student", IsActive = false, SubscriptionType = "Premium" };
Assert(CategoryAccessPolicy.CanAccess(freeStudent, 1, 2, defaults),
    "Free student should access unlocked category.");
Assert(!CategoryAccessPolicy.CanAccess(freeStudent, 1, 4, defaults),
    "Free student should not access locked category.");
Assert(CategoryAccessPolicy.CanAccess(premiumStudent, 1, 4, defaults),
    "Active Premium student should access locked category.");
Assert(!CategoryAccessPolicy.CanAccess(expiredPremium, 1, 4, defaults),
    "Expired Premium should not access locked category.");
Assert(!CategoryAccessPolicy.CanAccess(inactivePremium, 1, 2, defaults),
    "Inactive student should not access even Free category.");
Assert(PremiumEntitlement.IsActive(premiumStudent),
    "An active indefinite Premium grant must stay valid.");
Assert(!PremiumEntitlement.IsActive(expiredPremium),
    "An expired Premium grant must not access pre-answer solutions or reports.");
Assert(!PremiumEntitlement.IsActive(inactivePremium),
    "Disabled accounts must never retain Premium entitlements.");


Console.WriteLine("PASS: Free category selection, invalid configuration journey group size, Free/Premium entitlement and inactive accounts.");

// A stored geometry scene must render consistently in Next.js and Flutter.
static string DiagramJson(string objects, string altAr = "رسم هندسي") =>
    "{\"schemaVersion\":1,\"viewport\":{\"width\":360,\"height\":260}," +
    "\"altTextAr\":" + JsonSerializer.Serialize(altAr) +
    ",\"altTextEn\":\"Geometry figure\",\"objects\":[" + objects + "]}";

var signedArc = """{"id":"arc","type":"angle","cx":100,"cy":100,"radius":30,"startDegrees":90,"endDegrees":0}""";
Assert(GeometrySceneValidator.TryParse(DiagramJson(signedArc), out _),
    "A valid negative angle sweep must be accepted.");
Assert(!GeometrySceneValidator.TryParse(DiagramJson(signedArc, ""), out _),
    "Bilingual geometry alt text must not be blank.");
Assert(!GeometrySceneValidator.TryParse(
        DiagramJson(signedArc.Replace("\"endDegrees\":0", "\"endDegrees\":90")), out _),
    "A zero-angle arc must be rejected.");
Assert(!GeometrySceneValidator.TryParse(
        DiagramJson(signedArc.Replace("\"startDegrees\":90", "\"startDegrees\":360")), out _),
    "A sweep of magnitude 360 must be rejected.");
Assert(!GeometrySceneValidator.TryParse(
        DiagramJson("""{"id":"out","type":"point","x":10001,"y":0}"""), out _),
    "Primitive coordinates must respect shared +/-10000 bounds.");
// Reproduce the exact persistence shape emitted by AdminProblemDiagramsController.
var fullSceneJson = DiagramJson(signedArc);
Assert(GeometrySceneValidator.TryParse(fullSceneJson, out var fullScene),
    "Full authoring scene must validate.");
var storedGeometryJson = JsonSerializer.Serialize(new
{
    schemaVersion = 1,
    viewport = fullScene.GetProperty("viewport"),
    objects = fullScene.GetProperty("objects")
});
Assert(!GeometrySceneValidator.TryParse(storedGeometryJson, out _),
    "Authoring must still reject scenes lacking embedded bilingual descriptions.");
Assert(GeometrySceneValidator.TryParseStored(storedGeometryJson, "رسم هندسي", "Geometry figure", out var storedScene)
    && storedScene.GetProperty("objects").GetArrayLength() == 1,
    "Stored geometry must validate with separate bilingual description columns.");
Assert(!GeometrySceneValidator.TryParseStored(storedGeometryJson, "", "Geometry figure", out _),
    "Stored geometry must reject blank Arabic description.");
Assert(!GeometrySceneValidator.TryParseStored(storedGeometryJson, "رسم هندسي", new string('a', 501), out _),
    "Stored geometry must reject an overlong English description.");
Assert(!GeometrySceneValidator.TryParseStored(
    storedGeometryJson.Replace("\"radius\":30", "\"radius\":-30"),
    "رسم هندسي", "Geometry figure", out _),
    "Stored geometry must still reject invalid primitives.");
Console.WriteLine("PASS: geometry authoring and persistence contracts, bilingual alt text, bounded coordinates and signed arc validation.");

// Exercise the exact 69 offline pilot scenes, with their original answer choices.
// Synthetic question/solution text isolates scene persistence and document rendering;
// no network, production database or publishing operations are involved.
{
    using var pilotFixtures = JsonDocument.Parse("""[{"id":477,"scene":{"schemaVersion":1,"viewport":{"width":360,"height":150},"objects":[{"id":"axis","type":"segment","x1":32,"y1":82,"x2":328,"y2":82},{"id":"tick-0","type":"segment","x1":32,"y1":108,"x2":32,"y2":74,"label":"0"},{"id":"tick-1","type":"segment","x1":69,"y1":90,"x2":69,"y2":74},{"id":"tick-2","type":"segment","x1":106,"y1":90,"x2":106,"y2":74},{"id":"tick-3","type":"segment","x1":143,"y1":90,"x2":143,"y2":74},{"id":"tick-4","type":"segment","x1":180,"y1":90,"x2":180,"y2":74},{"id":"tick-5","type":"segment","x1":217,"y1":90,"x2":217,"y2":74},{"id":"tick-6","type":"segment","x1":254,"y1":90,"x2":254,"y2":74},{"id":"tick-7","type":"segment","x1":291,"y1":90,"x2":291,"y2":74},{"id":"tick-8","type":"segment","x1":328,"y1":108,"x2":328,"y2":74,"label":"1"},{"id":"marked-5","type":"point","x":217,"y":82}],"altTextAr":"خط أعداد من 0 إلى 1 مقسم إلى ثمانية أجزاء متساوية، مع علامة مميزة عند التدريجة الخامسة بعد الصفر.","altTextEn":"Number line from 0 to 1 in eight equal intervals, with the fifth tick after zero marked."},"options":[{"value":"\\frac38","correct":false},{"value":"\\frac58","correct":true},{"value":"\\frac57","correct":false},{"value":"\\frac85","correct":false}]},{"id":1603,"scene":{"schemaVersion":1,"viewport":{"width":360,"height":150},"objects":[{"id":"axis","type":"segment","x1":24,"y1":94,"x2":336,"y2":94},{"id":"axis-left-a","type":"segment","x1":24,"y1":94,"x2":31,"y2":89},{"id":"axis-left-b","type":"segment","x1":24,"y1":94,"x2":31,"y2":99},{"id":"axis-right-a","type":"segment","x1":336,"y1":94,"x2":329,"y2":89},{"id":"axis-right-b","type":"segment","x1":336,"y1":94,"x2":329,"y2":99},{"id":"tick-0","type":"segment","x1":32,"y1":120,"x2":32,"y2":86,"label":"-6"},{"id":"tick-1","type":"segment","x1":81.33333333333334,"y1":120,"x2":81.33333333333334,"y2":86,"label":"-5"},{"id":"tick-2","type":"segment","x1":130.66666666666669,"y1":120,"x2":130.66666666666669,"y2":86,"label":"-4"},{"id":"tick-3","type":"segment","x1":180,"y1":120,"x2":180,"y2":86,"label":"-3"},{"id":"tick-4","type":"segment","x1":229.33333333333334,"y1":120,"x2":229.33333333333334,"y2":86,"label":"-2"},{"id":"tick-5","type":"segment","x1":278.66666666666663,"y1":120,"x2":278.66666666666663,"y2":86,"label":"-1"},{"id":"tick-6","type":"segment","x1":328,"y1":120,"x2":328,"y2":86,"label":"0"},{"id":"solution-ray","type":"ray","x1":185,"y1":45,"x2":336,"y2":45},{"id":"endpoint","type":"circle","cx":180,"cy":45,"r":5}],"altTextAr":"خط أعداد يزداد نحو اليمين، وفوقه شعاع يبدأ عند -3 بدائرة مفتوحة ويمتد نحو اليمين.","altTextEn":"Number line increasing to the right, with a ray above it starting at -3 with a hollow circle and extending right."},"options":[{"value":"x>-3","correct":true},{"value":"x\\ge-3","correct":false},{"value":"x<-3","correct":false},{"value":"x\\le-3","correct":false}]},{"id":1604,"scene":{"schemaVersion":1,"viewport":{"width":360,"height":150},"objects":[{"id":"axis","type":"segment","x1":24,"y1":94,"x2":336,"y2":94},{"id":"axis-left-a","type":"segment","x1":24,"y1":94,"x2":31,"y2":89},{"id":"axis-left-b","type":"segment","x1":24,"y1":94,"x2":31,"y2":99},{"id":"axis-right-a","type":"segment","x1":336,"y1":94,"x2":329,"y2":89},{"id":"axis-right-b","type":"segment","x1":336,"y1":94,"x2":329,"y2":99},{"id":"tick-0","type":"segment","x1":32,"y1":120,"x2":32,"y2":86,"label":"1"},{"id":"tick-1","type":"segment","x1":81.33333333333334,"y1":120,"x2":81.33333333333334,"y2":86,"label":"2"},{"id":"tick-2","type":"segment","x1":130.66666666666669,"y1":120,"x2":130.66666666666669,"y2":86,"label":"3"},{"id":"tick-3","type":"segment","x1":180,"y1":120,"x2":180,"y2":86,"label":"4"},{"id":"tick-4","type":"segment","x1":229.33333333333334,"y1":120,"x2":229.33333333333334,"y2":86,"label":"5"},{"id":"tick-5","type":"segment","x1":278.66666666666663,"y1":120,"x2":278.66666666666663,"y2":86,"label":"6"},{"id":"tick-6","type":"segment","x1":328,"y1":120,"x2":328,"y2":86,"label":"7"},{"id":"solution-ray","type":"ray","x1":180,"y1":45,"x2":24,"y2":45},{"id":"endpoint","type":"point","x":180,"y":45}],"altTextAr":"خط أعداد يزداد نحو اليمين، وفوقه شعاع يبدأ عند 4 بدائرة مغلقة ويمتد نحو اليسار.","altTextEn":"Number line increasing to the right, with a ray above it starting at 4 with a filled circle and extending left."},"options":[{"value":"x<4","correct":false},{"value":"x\\le4","correct":true},{"value":"x\\ge4","correct":false},{"value":"x>4","correct":false}]},{"id":2176,"scene":{"schemaVersion":1,"viewport":{"width":360,"height":150},"objects":[{"id":"axis","type":"segment","x1":32,"y1":82,"x2":328,"y2":82},{"id":"tick-0","type":"segment","x1":32,"y1":108,"x2":32,"y2":74,"label":"0"},{"id":"tick-1","type":"segment","x1":81.33333333333334,"y1":90,"x2":81.33333333333334,"y2":74},{"id":"tick-2","type":"segment","x1":130.66666666666669,"y1":90,"x2":130.66666666666669,"y2":74},{"id":"tick-3","type":"segment","x1":180,"y1":90,"x2":180,"y2":74},{"id":"tick-4","type":"segment","x1":229.33333333333334,"y1":90,"x2":229.33333333333334,"y2":74},{"id":"tick-5","type":"segment","x1":278.66666666666663,"y1":90,"x2":278.66666666666663,"y2":74},{"id":"tick-6","type":"segment","x1":328,"y1":108,"x2":328,"y2":74,"label":"1"},{"id":"marked-2","type":"point","x":130.66666666666669,"y":82},{"id":"marked-5","type":"point","x":278.66666666666663,"y":82}],"altTextAr":"خط أعداد من 0 إلى 1 مقسم إلى ستة أجزاء متساوية، مع تمييز التدريجتين الثانية والخامسة بعد الصفر.","altTextEn":"Number line from 0 to 1 in six equal intervals, with the second and fifth ticks after zero marked."},"options":[{"value":"\\frac16","correct":false},{"value":"\\frac26","correct":false},{"value":"\\frac36","correct":true},{"value":"\\frac56","correct":false}]},{"id":2236,"scene":{"schemaVersion":1,"viewport":{"width":360,"height":150},"objects":[{"id":"axis","type":"segment","x1":24,"y1":94,"x2":336,"y2":94},{"id":"axis-left-a","type":"segment","x1":24,"y1":94,"x2":31,"y2":89},{"id":"axis-left-b","type":"segment","x1":24,"y1":94,"x2":31,"y2":99},{"id":"axis-right-a","type":"segment","x1":336,"y1":94,"x2":329,"y2":89},{"id":"axis-right-b","type":"segment","x1":336,"y1":94,"x2":329,"y2":99},{"id":"tick-0","type":"segment","x1":32,"y1":120,"x2":32,"y2":86,"label":"-4"},{"id":"tick-1","type":"segment","x1":69,"y1":120,"x2":69,"y2":86,"label":"-3"},{"id":"tick-2","type":"segment","x1":106,"y1":120,"x2":106,"y2":86,"label":"-2"},{"id":"tick-3","type":"segment","x1":143,"y1":120,"x2":143,"y2":86,"label":"-1"},{"id":"tick-4","type":"segment","x1":180,"y1":120,"x2":180,"y2":86,"label":"0"},{"id":"tick-5","type":"segment","x1":217,"y1":120,"x2":217,"y2":86,"label":"1"},{"id":"tick-6","type":"segment","x1":254,"y1":120,"x2":254,"y2":86,"label":"2"},{"id":"tick-7","type":"segment","x1":291,"y1":120,"x2":291,"y2":86,"label":"3"},{"id":"tick-8","type":"segment","x1":328,"y1":120,"x2":328,"y2":86,"label":"4"},{"id":"solution-ray","type":"ray","x1":111,"y1":45,"x2":336,"y2":45},{"id":"endpoint","type":"circle","cx":106,"cy":45,"r":5}],"altTextAr":"خط أعداد يزداد نحو اليمين، وفوقه شعاع يبدأ عند -2 بدائرة مفتوحة ويمتد نحو اليمين.","altTextEn":"Number line increasing to the right, with a ray above it starting at -2 with a hollow circle and extending right."},"options":[{"value":"-2","correct":true},{"value":"-1.9","correct":false},{"value":"0","correct":false},{"value":"3","correct":false}]},{"id":2267,"scene":{"schemaVersion":1,"viewport":{"width":360,"height":150},"objects":[{"id":"axis","type":"segment","x1":32,"y1":82,"x2":328,"y2":82},{"id":"tick-0","type":"segment","x1":32,"y1":108,"x2":32,"y2":74,"label":"0"},{"id":"tick-1","type":"segment","x1":69,"y1":90,"x2":69,"y2":74},{"id":"tick-2","type":"segment","x1":106,"y1":90,"x2":106,"y2":74},{"id":"tick-3","type":"segment","x1":143,"y1":90,"x2":143,"y2":74},{"id":"tick-4","type":"segment","x1":180,"y1":108,"x2":180,"y2":74,"label":"1"},{"id":"tick-5","type":"segment","x1":217,"y1":90,"x2":217,"y2":74},{"id":"tick-6","type":"segment","x1":254,"y1":90,"x2":254,"y2":74},{"id":"tick-7","type":"segment","x1":291,"y1":90,"x2":291,"y2":74},{"id":"tick-8","type":"segment","x1":328,"y1":108,"x2":328,"y2":74,"label":"2"},{"id":"marked-5","type":"point","x":217,"y":82}],"altTextAr":"خط أعداد من 0 إلى 2، كل وحدة مقسمة إلى أربعة أجزاء متساوية، مع تمييز أول تدريجة بعد 1.","altTextEn":"Number line from 0 to 2 with four equal intervals per unit; the first tick after 1 is marked."},"options":[{"value":"\\frac14","correct":false},{"value":"\\frac34","correct":false},{"value":"\\frac44","correct":false},{"value":"\\frac54","correct":true}]},{"id":3128,"scene":{"schemaVersion":1,"viewport":{"width":360,"height":150},"objects":[{"id":"axis","type":"segment","x1":32,"y1":82,"x2":328,"y2":82},{"id":"tick-0","type":"segment","x1":32,"y1":108,"x2":32,"y2":74,"label":"0"},{"id":"tick-1","type":"segment","x1":91.2,"y1":90,"x2":91.2,"y2":74},{"id":"tick-2","type":"segment","x1":150.4,"y1":90,"x2":150.4,"y2":74},{"id":"tick-3","type":"segment","x1":209.6,"y1":90,"x2":209.6,"y2":74},{"id":"tick-4","type":"segment","x1":268.8,"y1":90,"x2":268.8,"y2":74},{"id":"tick-5","type":"segment","x1":328,"y1":108,"x2":328,"y2":74,"label":"1"},{"id":"marked-1","type":"point","x":91.2,"y":82}],"altTextAr":"خط أعداد من 0 إلى 1 عليه ست تدريجات متساوية التباعد، تشمل الطرفين، مع تمييز أول تدريجة داخلية.","altTextEn":"Number line from 0 to 1 with six equally spaced ticks including both endpoints; the first interior tick is marked."},"options":[{"value":"\\frac{1}{6}","correct":false},{"value":"\\frac{1}{4}","correct":false},{"value":"\\frac{1}{5}","correct":true},{"value":"\\frac{2}{5}","correct":false}]},{"id":3129,"scene":{"schemaVersion":1,"viewport":{"width":360,"height":150},"objects":[{"id":"axis","type":"segment","x1":32,"y1":82,"x2":328,"y2":82},{"id":"tick-0","type":"segment","x1":32,"y1":108,"x2":32,"y2":74,"label":"0"},{"id":"tick-1","type":"segment","x1":69,"y1":90,"x2":69,"y2":74},{"id":"tick-2","type":"segment","x1":106,"y1":90,"x2":106,"y2":74},{"id":"tick-3","type":"segment","x1":143,"y1":90,"x2":143,"y2":74},{"id":"tick-4","type":"segment","x1":180,"y1":108,"x2":180,"y2":74,"label":"1"},{"id":"tick-5","type":"segment","x1":217,"y1":90,"x2":217,"y2":74},{"id":"tick-6","type":"segment","x1":254,"y1":90,"x2":254,"y2":74},{"id":"tick-7","type":"segment","x1":291,"y1":90,"x2":291,"y2":74},{"id":"tick-8","type":"segment","x1":328,"y1":108,"x2":328,"y2":74,"label":"2"},{"id":"marked-3","type":"point","x":143,"y":82}],"altTextAr":"خط أعداد من 0 إلى 2 مقسم إلى ثمانية أجزاء متساوية، مع تمييز التدريجة الثالثة بعد الصفر.","altTextEn":"Number line from 0 to 2 in eight equal intervals; the third tick after zero is marked."},"options":[{"value":"\\frac{3}{8}","correct":false},{"value":"\\frac{3}{4}","correct":true},{"value":"\\frac{1}{4}","correct":false},{"value":"\\frac{3}{2}","correct":false}]},{"id":2140,"scene":{"schemaVersion":1,"viewport":{"width":360,"height":160},"objects":[{"id":"triangle","type":"polygon","points":[{"x":84,"y":35},{"x":35,"y":126},{"x":133,"y":126}]},{"id":"square","type":"polygon","points":[{"x":208,"y":38},{"x":296,"y":38},{"x":296,"y":126},{"x":208,"y":126}]}],"altTextAr":"مثلث ومربع منفصلان، لا يتلامسان.","altTextEn":"A separate triangle and square, not touching."},"options":[{"value":"3","correct":false},{"value":"4","correct":false},{"value":"6","correct":false},{"value":"7","correct":true}]},{"id":2264,"scene":{"schemaVersion":1,"viewport":{"width":360,"height":160},"objects":[{"id":"shape-A","type":"polygon","points":[{"x":42,"y":54},{"x":114,"y":54},{"x":114,"y":126},{"x":42,"y":126}],"label":"A"},{"id":"shape-B","type":"polygon","points":[{"x":188,"y":54},{"x":314,"y":54},{"x":314,"y":126},{"x":188,"y":126}],"label":"B"}],"altTextAr":"الشكل A له أربعة أضلاع متساوية وأربع زوايا قائمة، والشكل B مستطيل أطول أفقياً من ارتفاعه.","altTextEn":"Shape A has four equal sides and four right angles; shape B is a rectangle wider than it is tall."},"options":[{"value":"0","correct":false},{"value":"1","correct":true},{"value":"2","correct":false},{"value":"4","correct":false}]},{"id":2373,"scene":{"schemaVersion":1,"viewport":{"width":360,"height":160},"objects":[{"id":"left","type":"segment","x1":120,"y1":45,"x2":120,"y2":125},{"id":"bottom","type":"segment","x1":120,"y1":125,"x2":200,"y2":125},{"id":"right","type":"segment","x1":200,"y1":125,"x2":200,"y2":45}],"altTextAr":"ثلاث قطع مستقيمة متساوية الطول تشكل الجانبين والأسفل من مربع مفتوح من الأعلى.","altTextEn":"Three equal straight sticks form the left, bottom and right sides of a square open at the top."},"options":[{"value":"1","correct":true},{"value":"2","correct":false},{"value":"3","correct":false},{"value":"4","correct":false}]},{"id":3155,"scene":{"schemaVersion":1,"viewport":{"width":360,"height":160},"objects":[{"id":"equal-sticks","type":"polygon","points":[{"x":116,"y":45},{"x":216,"y":45},{"x":276,"y":125},{"x":176,"y":125}]}],"altTextAr":"شكل رباعي مغلق بأربعة أضلاع متساوية، مائل بحيث زواياه غير قائمة.","altTextEn":"A closed quadrilateral with four equal sides, slanted so its corners are not right angles."},"options":[{"value":"A","correct":false},{"value":"B","correct":false},{"value":"C","correct":true},{"value":"D","correct":false}]},{"id":823,"scene":{"schemaVersion":1,"viewport":{"width":360,"height":205},"objects":[{"id":"label-A","type":"segment","x1":20,"y1":64,"x2":20,"y2":66,"label":"A"},{"id":"label-B","type":"segment","x1":20,"y1":120,"x2":20,"y2":122,"label":"B"},{"id":"A-0","type":"polygon","points":[{"x":65,"y":43},{"x":68.2328188876086,"y":51.55040653093779},{"x":77.363734711837,"y":51.982779073125684},{"x":70.23081083962335,"y":57.69959346906221},{"x":72.64120827980216,"y":66.51722092687432},{"x":65,"y":61.5},{"x":57.35879172019785,"y":66.51722092687432},{"x":59.769189160376655,"y":57.69959346906221},{"x":52.636265288163,"y":51.98277907312568},{"x":61.7671811123914,"y":51.55040653093779}]},{"id":"A-1","type":"polygon","points":[{"x":113,"y":43},{"x":116.2328188876086,"y":51.55040653093779},{"x":125.363734711837,"y":51.982779073125684},{"x":118.23081083962335,"y":57.69959346906221},{"x":120.64120827980216,"y":66.51722092687432},{"x":113,"y":61.5},{"x":105.35879172019786,"y":66.51722092687432},{"x":107.76918916037665,"y":57.69959346906221},{"x":100.636265288163,"y":51.98277907312568},{"x":109.7671811123914,"y":51.55040653093779}]},{"id":"A-2","type":"polygon","points":[{"x":161,"y":43},{"x":164.2328188876086,"y":51.55040653093779},{"x":173.363734711837,"y":51.982779073125684},{"x":166.23081083962333,"y":57.69959346906221},{"x":168.64120827980216,"y":66.51722092687432},{"x":161,"y":61.5},{"x":153.35879172019784,"y":66.51722092687432},{"x":155.76918916037667,"y":57.69959346906221},{"x":148.636265288163,"y":51.98277907312568},{"x":157.7671811123914,"y":51.55040653093779}]},{"id":"A-3","type":"polygon","points":[{"x":209,"y":43},{"x":212.2328188876086,"y":51.55040653093779},{"x":221.363734711837,"y":51.982779073125684},{"x":214.23081083962333,"y":57.69959346906221},{"x":216.64120827980216,"y":66.51722092687432},{"x":209,"y":61.5},{"x":201.35879172019784,"y":66.51722092687432},{"x":203.76918916037667,"y":57.69959346906221},{"x":196.636265288163,"y":51.98277907312568},{"x":205.7671811123914,"y":51.55040653093779}]},{"id":"A-4","type":"polygon","points":[{"x":257,"y":43},{"x":260.23281888760863,"y":51.55040653093779},{"x":269.36373471183697,"y":51.982779073125684},{"x":262.23081083962336,"y":57.69959346906221},{"x":264.64120827980213,"y":66.51722092687432},{"x":257,"y":61.5},{"x":249.35879172019784,"y":66.51722092687432},{"x":251.76918916037667,"y":57.69959346906221},{"x":244.636265288163,"y":51.98277907312568},{"x":253.7671811123914,"y":51.55040653093779}]},{"id":"A-5","type":"polygon","points":[{"x":305,"y":43},{"x":308.23281888760863,"y":51.55040653093779},{"x":317.36373471183697,"y":51.982779073125684},{"x":310.23081083962336,"y":57.69959346906221},{"x":312.64120827980213,"y":66.51722092687432},{"x":305,"y":61.5},{"x":297.35879172019787,"y":66.51722092687432},{"x":299.76918916037664,"y":57.69959346906221},{"x":292.63626528816303,"y":51.98277907312568},{"x":301.76718111239137,"y":51.55040653093779}]},{"id":"B-0","type":"polygon","points":[{"x":65,"y":99},{"x":68.2328188876086,"y":107.55040653093779},{"x":77.363734711837,"y":107.98277907312568},{"x":70.23081083962335,"y":113.69959346906221},{"x":72.64120827980216,"y":122.51722092687432},{"x":65,"y":117.5},{"x":57.35879172019785,"y":122.51722092687432},{"x":59.769189160376655,"y":113.69959346906221},{"x":52.636265288163,"y":107.98277907312568},{"x":61.7671811123914,"y":107.55040653093779}]},{"id":"B-1","type":"polygon","points":[{"x":113,"y":99},{"x":116.2328188876086,"y":107.55040653093779},{"x":125.363734711837,"y":107.98277907312568},{"x":118.23081083962335,"y":113.69959346906221},{"x":120.64120827980216,"y":122.51722092687432},{"x":113,"y":117.5},{"x":105.35879172019786,"y":122.51722092687432},{"x":107.76918916037665,"y":113.69959346906221},{"x":100.636265288163,"y":107.98277907312568},{"x":109.7671811123914,"y":107.55040653093779}]},{"id":"B-2","type":"polygon","points":[{"x":161,"y":99},{"x":164.2328188876086,"y":107.55040653093779},{"x":173.363734711837,"y":107.98277907312568},{"x":166.23081083962333,"y":113.69959346906221},{"x":168.64120827980216,"y":122.51722092687432},{"x":161,"y":117.5},{"x":153.35879172019784,"y":122.51722092687432},{"x":155.76918916037667,"y":113.69959346906221},{"x":148.636265288163,"y":107.98277907312568},{"x":157.7671811123914,"y":107.55040653093779}]},{"id":"legend-star","type":"polygon","points":[{"x":65,"y":157},{"x":68.2328188876086,"y":165.55040653093778},{"x":77.363734711837,"y":165.9827790731257},{"x":70.23081083962335,"y":171.69959346906222},{"x":72.64120827980216,"y":180.5172209268743},{"x":65,"y":175.5},{"x":57.35879172019785,"y":180.5172209268743},{"x":59.769189160376655,"y":171.69959346906222},{"x":52.636265288163,"y":165.98277907312567},{"x":61.7671811123914,"y":165.55040653093778}]},{"id":"legend-value","type":"segment","x1":84,"y1":178,"x2":84,"y2":180,"label":"= 4"}],"altTextAr":"مخطط تصويري: المجموعة A ست نجوم، والمجموعة B ثلاث نجوم. كل نجمة تمثل أربعة كتب.","altTextEn":"Pictograph: group A has six stars and group B has three stars. Each star represents four books."},"options":[{"value":"3","correct":false},{"value":"9","correct":false},{"value":"12","correct":true},{"value":"36","correct":false}]},{"id":2918,"scene":{"schemaVersion":1,"viewport":{"width":360,"height":205},"objects":[{"id":"circle","type":"circle","cx":180,"cy":100,"r":70},{"id":"boundary-0","type":"segment","x1":180,"y1":100,"x2":250,"y2":100},{"id":"boundary-1","type":"segment","x1":180,"y1":100,"x2":180,"y2":170},{"id":"boundary-2","type":"segment","x1":180,"y1":100,"x2":123.36881039375368,"y2":58.855032339526886},{"id":"label-90","type":"segment","x1":262,"y1":174,"x2":229.49747468305833,"y2":149.49747468305833,"label":"90°"},{"id":"label-126","type":"segment","x1":40,"y1":143,"x2":117.62954330681426,"y2":131.77933498176827,"label":"126°"}],"altTextAr":"دائرة مقسمة إلى ثلاثة قطاعات. قطاعان محددان بقياسي 90° و126°، والقطاع الثالث غير معلّم.","altTextEn":"A circle split into three sectors, two labeled 90° and 126°, and the third unlabeled."},"options":[{"value":"60","correct":false},{"value":"40","correct":true},{"value":"144","correct":false},{"value":"25","correct":false}]},{"id":2920,"scene":{"schemaVersion":1,"viewport":{"width":360,"height":205},"objects":[{"id":"axis-y","type":"segment","x1":56,"y1":150,"x2":56,"y2":30},{"id":"axis-x","type":"segment","x1":56,"y1":150,"x2":330,"y2":150},{"id":"tick-90","type":"segment","x1":12,"y1":155,"x2":56,"y2":150,"label":"90"},{"id":"tick-95","type":"segment","x1":12,"y1":105,"x2":56,"y2":100,"label":"95"},{"id":"tick-100","type":"segment","x1":12,"y1":55,"x2":56,"y2":50,"label":"100"},{"id":"bar-1","type":"polygon","points":[{"x":110,"y":150},{"x":166,"y":150},{"x":166,"y":100},{"x":110,"y":100}]},{"id":"bar-2","type":"polygon","points":[{"x":226,"y":150},{"x":282,"y":150},{"x":282,"y":50},{"x":226,"y":50}]},{"id":"label-1","type":"segment","x1":131,"y1":178,"x2":131,"y2":180,"label":"1"},{"id":"label-2","type":"segment","x1":247,"y1":178,"x2":247,"y2":180,"label":"2"},{"id":"break-a","type":"segment","x1":56,"y1":156,"x2":62,"y2":162},{"id":"break-b","type":"segment","x1":62,"y1":162,"x2":50,"y2":168},{"id":"break-c","type":"segment","x1":50,"y1":168,"x2":56,"y2":174}],"altTextAr":"مخطط عمودين بمحور رأسي يبدأ عند 90. يصل العمود الأول إلى 95 والثاني إلى 100.","altTextEn":"Two bars on a vertical axis starting at 90; the first reaches 95 and the second reaches 100."},"options":[{"value":"\\frac{100}{95}","correct":false},{"value":"5","correct":false},{"value":"2","correct":true},{"value":"10","correct":false}]},{"id":2097,"scene":{"schemaVersion":1,"viewport":{"width":360,"height":160},"objects":[{"id":"A","type":"polygon","points":[{"x":50,"y":42},{"x":20,"y":97},{"x":80,"y":97}],"label":"A"},{"id":"B-left","type":"segment","x1":130,"y1":42,"x2":100,"y2":97,"label":"B"},{"id":"B-bottom","type":"segment","x1":100,"y1":97,"x2":160,"y2":97},{"id":"B-right","type":"segment","x1":160,"y1":97,"x2":137,"y2":55},{"id":"C","type":"polygon","points":[{"x":186,"y":42},{"x":241,"y":42},{"x":241,"y":97},{"x":186,"y":97}],"label":"C"},{"id":"D","type":"circle","cx":298,"cy":70,"r":29,"label":"D"}],"altTextAr":"أربعة أشكال: A مثلث مغلق، B ثلاثة أضلاع بينها فتحة، C شكل رباعي مغلق، D دائرة.","altTextEn":"Four shapes: A closed three-sided shape, B three straight sides with a gap, C closed four-sided shape, D circle."},"options":[{"value":"A","correct":true},{"value":"B","correct":false},{"value":"C","correct":false},{"value":"D","correct":false}]},{"id":2098,"scene":{"schemaVersion":1,"viewport":{"width":360,"height":160},"objects":[{"id":"left-tile","type":"polygon","points":[{"x":88,"y":42},{"x":178,"y":42},{"x":178,"y":132},{"x":88,"y":132}]},{"id":"right-tile","type":"polygon","points":[{"x":178,"y":42},{"x":268,"y":42},{"x":268,"y":132},{"x":178,"y":132}]}],"altTextAr":"بلاطتان مربعتان متطابقتان تتشاركان ضلعاً رأسياً كاملاً دون تداخل.","altTextEn":"Two identical square tiles sharing a full vertical edge without overlap."},"options":[{"value":"A","correct":false},{"value":"B","correct":true},{"value":"C","correct":false},{"value":"D","correct":false}]},{"id":2102,"scene":{"schemaVersion":1,"viewport":{"width":360,"height":160},"objects":[{"id":"tile-0","type":"polygon","points":[{"x":96,"y":28},{"x":136,"y":28},{"x":136,"y":68},{"x":96,"y":68}]},{"id":"tile-1","type":"polygon","points":[{"x":136,"y":28},{"x":176,"y":28},{"x":176,"y":68},{"x":136,"y":68}]},{"id":"tile-2","type":"polygon","points":[{"x":176,"y":28},{"x":216,"y":28},{"x":216,"y":68},{"x":176,"y":68}]},{"id":"tile-3","type":"polygon","points":[{"x":216,"y":28},{"x":256,"y":28},{"x":256,"y":68},{"x":216,"y":68}]},{"id":"tile-4","type":"polygon","points":[{"x":96,"y":68},{"x":136,"y":68},{"x":136,"y":108},{"x":96,"y":108}]},{"id":"tile-5","type":"polygon","points":[{"x":136,"y":68},{"x":176,"y":68},{"x":176,"y":108},{"x":136,"y":108}]},{"id":"tile-6","type":"polygon","points":[{"x":176,"y":68},{"x":216,"y":68},{"x":216,"y":108},{"x":176,"y":108}]},{"id":"tile-7","type":"polygon","points":[{"x":216,"y":68},{"x":256,"y":68},{"x":256,"y":108},{"x":216,"y":108}]},{"id":"tile-8","type":"polygon","points":[{"x":96,"y":108},{"x":136,"y":108},{"x":136,"y":148},{"x":96,"y":148}]},{"id":"tile-9","type":"polygon","points":[{"x":136,"y":108},{"x":176,"y":108},{"x":176,"y":148},{"x":136,"y":148}]},{"id":"tile-10","type":"polygon","points":[{"x":176,"y":108},{"x":216,"y":108},{"x":216,"y":148},{"x":176,"y":148}]}],"altTextAr":"ثلاثة صفوف، في كل من الصفين الأول والثاني أربعة مربعات، وفي الصف الثالث أزيل مربع واحد من الطرف.","altTextEn":"Three rows, four squares in each of the first two rows, with one end square removed from the third row."},"options":[{"value":"8","correct":false},{"value":"10","correct":false},{"value":"11","correct":true},{"value":"12","correct":false}]},{"id":2114,"scene":{"schemaVersion":1,"viewport":{"width":360,"height":160},"objects":[{"id":"triangle","type":"polygon","points":[{"x":92,"y":42},{"x":46,"y":127},{"x":138,"y":127}]},{"id":"square","type":"polygon","points":[{"x":214,"y":42},{"x":299,"y":42},{"x":299,"y":127},{"x":214,"y":127}]}],"altTextAr":"مثلث ومربع منفصلان.","altTextEn":"A separate triangle and square."},"options":[{"value":"A","correct":false},{"value":"B","correct":false},{"value":"C","correct":true},{"value":"D","correct":false}]},{"id":2194,"scene":{"schemaVersion":1,"viewport":{"width":360,"height":160},"objects":[{"id":"left-triangle","type":"polygon","points":[{"x":180,"y":36},{"x":100,"y":88},{"x":180,"y":140}]},{"id":"right-triangle","type":"polygon","points":[{"x":180,"y":36},{"x":180,"y":140},{"x":260,"y":88}]}],"altTextAr":"مثلثان على جانبي ضلع رأسي مشترك، دون تداخل المساحتين.","altTextEn":"Two triangles on opposite sides of a shared vertical edge, without overlapping interiors."},"options":[{"value":"2","correct":false},{"value":"3","correct":false},{"value":"4","correct":true},{"value":"6","correct":false}]},{"id":2459,"scene":{"schemaVersion":1,"viewport":{"width":360,"height":160},"objects":[{"id":"A","type":"polygon","points":[{"x":24,"y":45},{"x":80,"y":45},{"x":80,"y":101},{"x":24,"y":101}],"label":"A"},{"id":"B","type":"polygon","points":[{"x":137.5,"y":45},{"x":105,"y":101},{"x":170,"y":101}],"label":"B"},{"id":"C","type":"circle","cx":220,"cy":73,"r":28,"label":"C"},{"id":"D","type":"polygon","points":[{"x":267,"y":50},{"x":340,"y":50},{"x":340,"y":96},{"x":267,"y":96}],"label":"D"}],"altTextAr":"الأشكال A مربع، B مثلث، C دائرة، D مستطيل.","altTextEn":"Shapes A square, B triangle, C circle, D rectangle."},"options":[{"value":"A","correct":false},{"value":"B","correct":false},{"value":"C","correct":true},{"value":"D","correct":false}]},{"id":2591,"scene":{"schemaVersion":1,"viewport":{"width":360,"height":160},"objects":[{"id":"stick-1","type":"segment","x1":24,"y1":65,"x2":76,"y2":65},{"id":"stick-2","type":"segment","x1":89,"y1":65,"x2":141,"y2":65},{"id":"stick-3","type":"segment","x1":154,"y1":65,"x2":206,"y2":65},{"id":"stick-4","type":"segment","x1":219,"y1":65,"x2":271,"y2":65},{"id":"stick-5","type":"segment","x1":284,"y1":65,"x2":336,"y2":65}],"altTextAr":"خمسة عيدان مستقيمة منفصلة ومتساوية الطول.","altTextEn":"Five separate straight sticks of equal length."},"options":[{"value":"2","correct":false},{"value":"3","correct":false},{"value":"6","correct":false},{"value":"1","correct":true}]},{"id":2058,"scene":{"schemaVersion":1,"viewport":{"width":360,"height":230},"objects":[{"id":"dial","type":"circle","cx":180,"cy":115,"r":100},{"id":"tick-1","type":"segment","x1":225,"y1":37.05771365940052,"x2":229,"y2":30.129510429125006},{"id":"number-1","type":"segment","x1":207,"y1":62.18206931238265,"x2":207.25,"y2":62.18206931238265,"label":"1"},{"id":"tick-2","type":"segment","x1":257.9422863405995,"y1":70,"x2":264.87048957087495,"y2":65.99999999999999},{"id":"number-2","type":"segment","x1":234.81793068761732,"y1":90,"x2":235.06793068761732,"y2":90,"label":"2"},{"id":"tick-3","type":"segment","x1":270,"y1":115,"x2":278,"y2":115},{"id":"number-3","type":"segment","x1":245,"y1":128,"x2":245.25,"y2":128,"label":"3"},{"id":"tick-4","type":"segment","x1":257.9422863405995,"y1":159.99999999999997,"x2":264.870489570875,"y2":163.99999999999997},{"id":"number-4","type":"segment","x1":234.81793068761735,"y1":166,"x2":235.06793068761735,"y2":166,"label":"4"},{"id":"tick-5","type":"segment","x1":225,"y1":192.94228634059948,"x2":229,"y2":199.870489570875},{"id":"number-5","type":"segment","x1":207,"y1":193.81793068761735,"x2":207.25,"y2":193.81793068761735,"label":"5"},{"id":"tick-6","type":"segment","x1":180,"y1":205,"x2":180,"y2":213},{"id":"number-6","type":"segment","x1":169,"y1":204,"x2":169.25,"y2":204,"label":"6"},{"id":"tick-7","type":"segment","x1":135,"y1":192.94228634059948,"x2":131,"y2":199.87048957087498},{"id":"number-7","type":"segment","x1":131,"y1":193.81793068761732,"x2":131.25,"y2":193.81793068761732,"label":"7"},{"id":"tick-8","type":"segment","x1":102.05771365940055,"y1":160.00000000000006,"x2":95.12951042912503,"y2":164.00000000000006},{"id":"number-8","type":"segment","x1":103.18206931238268,"y1":166.00000000000003,"x2":103.43206931238268,"y2":166.00000000000003,"label":"8"},{"id":"tick-9","type":"segment","x1":90,"y1":115.00000000000001,"x2":82,"y2":115.00000000000001},{"id":"number-9","type":"segment","x1":93,"y1":128,"x2":93.25,"y2":128,"label":"9"},{"id":"tick-10","type":"segment","x1":102.05771365940052,"y1":70,"x2":95.12951042912502,"y2":65.99999999999999},{"id":"number-10","type":"segment","x1":99.18206931238267,"y1":90,"x2":99.43206931238267,"y2":90,"label":"10"},{"id":"tick-11","type":"segment","x1":134.99999999999994,"y1":37.05771365940055,"x2":130.99999999999994,"y2":30.129510429125034},{"id":"number-11","type":"segment","x1":126.99999999999997,"y1":62.18206931238268,"x2":127.24999999999997,"y2":62.18206931238268,"label":"11"},{"id":"tick-12","type":"segment","x1":179.99999999999997,"y1":25,"x2":179.99999999999997,"y2":17},{"id":"number-12","type":"segment","x1":164.99999999999997,"y1":52,"x2":165.24999999999997,"y2":52,"label":"12"},{"id":"hour-hand","type":"segment","x1":180,"y1":115,"x2":227.33036548816435,"y2":102.31786678997648},{"id":"minute-hand","type":"segment","x1":180,"y1":115,"x2":180,"y2":200},{"id":"pivot","type":"point","x":180,"y":115}],"altTextAr":"ساعة عقارب؛ العقرب الطويل عند الرقم 6 والقصير في منتصف المسافة بين 2 و3.","altTextEn":"Analog clock with the long hand at 6 and the short hand halfway between 2 and 3."},"options":[{"value":"2{:}00","correct":false},{"value":"2{:}30","correct":true},{"value":"3{:}00","correct":false},{"value":"6{:}02","correct":false}]},{"id":2193,"scene":{"schemaVersion":1,"viewport":{"width":360,"height":230},"objects":[{"id":"dial","type":"circle","cx":180,"cy":115,"r":100},{"id":"tick-1","type":"segment","x1":225,"y1":37.05771365940052,"x2":229,"y2":30.129510429125006},{"id":"number-1","type":"segment","x1":207,"y1":62.18206931238265,"x2":207.25,"y2":62.18206931238265,"label":"1"},{"id":"tick-2","type":"segment","x1":257.9422863405995,"y1":70,"x2":264.87048957087495,"y2":65.99999999999999},{"id":"number-2","type":"segment","x1":234.81793068761732,"y1":90,"x2":235.06793068761732,"y2":90,"label":"2"},{"id":"tick-3","type":"segment","x1":270,"y1":115,"x2":278,"y2":115},{"id":"number-3","type":"segment","x1":245,"y1":128,"x2":245.25,"y2":128,"label":"3"},{"id":"tick-4","type":"segment","x1":257.9422863405995,"y1":159.99999999999997,"x2":264.870489570875,"y2":163.99999999999997},{"id":"number-4","type":"segment","x1":234.81793068761735,"y1":166,"x2":235.06793068761735,"y2":166,"label":"4"},{"id":"tick-5","type":"segment","x1":225,"y1":192.94228634059948,"x2":229,"y2":199.870489570875},{"id":"number-5","type":"segment","x1":207,"y1":193.81793068761735,"x2":207.25,"y2":193.81793068761735,"label":"5"},{"id":"tick-6","type":"segment","x1":180,"y1":205,"x2":180,"y2":213},{"id":"number-6","type":"segment","x1":169,"y1":204,"x2":169.25,"y2":204,"label":"6"},{"id":"tick-7","type":"segment","x1":135,"y1":192.94228634059948,"x2":131,"y2":199.87048957087498},{"id":"number-7","type":"segment","x1":131,"y1":193.81793068761732,"x2":131.25,"y2":193.81793068761732,"label":"7"},{"id":"tick-8","type":"segment","x1":102.05771365940055,"y1":160.00000000000006,"x2":95.12951042912503,"y2":164.00000000000006},{"id":"number-8","type":"segment","x1":103.18206931238268,"y1":166.00000000000003,"x2":103.43206931238268,"y2":166.00000000000003,"label":"8"},{"id":"tick-9","type":"segment","x1":90,"y1":115.00000000000001,"x2":82,"y2":115.00000000000001},{"id":"number-9","type":"segment","x1":93,"y1":128,"x2":93.25,"y2":128,"label":"9"},{"id":"tick-10","type":"segment","x1":102.05771365940052,"y1":70,"x2":95.12951042912502,"y2":65.99999999999999},{"id":"number-10","type":"segment","x1":99.18206931238267,"y1":90,"x2":99.43206931238267,"y2":90,"label":"10"},{"id":"tick-11","type":"segment","x1":134.99999999999994,"y1":37.05771365940055,"x2":130.99999999999994,"y2":30.129510429125034},{"id":"number-11","type":"segment","x1":126.99999999999997,"y1":62.18206931238268,"x2":127.24999999999997,"y2":62.18206931238268,"label":"11"},{"id":"tick-12","type":"segment","x1":179.99999999999997,"y1":25,"x2":179.99999999999997,"y2":17},{"id":"number-12","type":"segment","x1":164.99999999999997,"y1":52,"x2":165.24999999999997,"y2":52,"label":"12"},{"id":"hour-hand","type":"segment","x1":180,"y1":115,"x2":137.56475521456252,"y2":90.5},{"id":"minute-hand","type":"segment","x1":180,"y1":115,"x2":180,"y2":30},{"id":"pivot","type":"point","x":180,"y":115}],"altTextAr":"ساعة عند بداية الفترة؛ العقرب القصير عند 10 والطويل عند 12.","altTextEn":"Clock at the start of the interval; short hand at 10 and long hand at 12."},"options":[{"value":"9","correct":false},{"value":"10","correct":false},{"value":"11","correct":true},{"value":"12","correct":false}]},{"id":3097,"scene":{"schemaVersion":1,"viewport":{"width":360,"height":230},"objects":[{"id":"dial","type":"circle","cx":180,"cy":115,"r":100},{"id":"tick-1","type":"segment","x1":225,"y1":37.05771365940052,"x2":229,"y2":30.129510429125006},{"id":"number-1","type":"segment","x1":207,"y1":62.18206931238265,"x2":207.25,"y2":62.18206931238265,"label":"1"},{"id":"tick-2","type":"segment","x1":257.9422863405995,"y1":70,"x2":264.87048957087495,"y2":65.99999999999999},{"id":"number-2","type":"segment","x1":234.81793068761732,"y1":90,"x2":235.06793068761732,"y2":90,"label":"2"},{"id":"tick-3","type":"segment","x1":270,"y1":115,"x2":278,"y2":115},{"id":"number-3","type":"segment","x1":245,"y1":128,"x2":245.25,"y2":128,"label":"3"},{"id":"tick-4","type":"segment","x1":257.9422863405995,"y1":159.99999999999997,"x2":264.870489570875,"y2":163.99999999999997},{"id":"number-4","type":"segment","x1":234.81793068761735,"y1":166,"x2":235.06793068761735,"y2":166,"label":"4"},{"id":"tick-5","type":"segment","x1":225,"y1":192.94228634059948,"x2":229,"y2":199.870489570875},{"id":"number-5","type":"segment","x1":207,"y1":193.81793068761735,"x2":207.25,"y2":193.81793068761735,"label":"5"},{"id":"tick-6","type":"segment","x1":180,"y1":205,"x2":180,"y2":213},{"id":"number-6","type":"segment","x1":169,"y1":204,"x2":169.25,"y2":204,"label":"6"},{"id":"tick-7","type":"segment","x1":135,"y1":192.94228634059948,"x2":131,"y2":199.87048957087498},{"id":"number-7","type":"segment","x1":131,"y1":193.81793068761732,"x2":131.25,"y2":193.81793068761732,"label":"7"},{"id":"tick-8","type":"segment","x1":102.05771365940055,"y1":160.00000000000006,"x2":95.12951042912503,"y2":164.00000000000006},{"id":"number-8","type":"segment","x1":103.18206931238268,"y1":166.00000000000003,"x2":103.43206931238268,"y2":166.00000000000003,"label":"8"},{"id":"tick-9","type":"segment","x1":90,"y1":115.00000000000001,"x2":82,"y2":115.00000000000001},{"id":"number-9","type":"segment","x1":93,"y1":128,"x2":93.25,"y2":128,"label":"9"},{"id":"tick-10","type":"segment","x1":102.05771365940052,"y1":70,"x2":95.12951042912502,"y2":65.99999999999999},{"id":"number-10","type":"segment","x1":99.18206931238267,"y1":90,"x2":99.43206931238267,"y2":90,"label":"10"},{"id":"tick-11","type":"segment","x1":134.99999999999994,"y1":37.05771365940055,"x2":130.99999999999994,"y2":30.129510429125034},{"id":"number-11","type":"segment","x1":126.99999999999997,"y1":62.18206931238268,"x2":127.24999999999997,"y2":62.18206931238268,"label":"11"},{"id":"tick-12","type":"segment","x1":179.99999999999997,"y1":25,"x2":179.99999999999997,"y2":17},{"id":"number-12","type":"segment","x1":164.99999999999997,"y1":52,"x2":165.24999999999997,"y2":52,"label":"12"},{"id":"hour-hand","type":"segment","x1":180,"y1":115,"x2":209.8293100214273,"y2":153.87431367427052},{"id":"minute-hand","type":"segment","x1":180,"y1":115,"x2":95,"y2":115.00000000000001},{"id":"pivot","type":"point","x":180,"y":115}],"altTextAr":"ساعة عقارب؛ العقرب الطويل عند 9 والقصير بين 4 و5، أقرب إلى 5.","altTextEn":"Analog clock with the long hand at 9 and the short hand between 4 and 5, closer to 5."},"options":[{"value":"9","correct":false},{"value":"15","correct":true},{"value":"45","correct":false},{"value":"51","correct":false}]},{"id":1811,"scene":{"schemaVersion":1,"viewport":{"width":380,"height":164},"objects":[{"id":"ruler","type":"polygon","points":[{"x":25,"y":100},{"x":333,"y":100},{"x":333,"y":150},{"x":25,"y":150}]},{"id":"tick-0","type":"segment","x1":35,"y1":100,"x2":35,"y2":116},{"id":"tick-1","type":"segment","x1":59,"y1":100,"x2":59,"y2":116},{"id":"tick-2","type":"segment","x1":83,"y1":100,"x2":83,"y2":116},{"id":"tick-3","type":"segment","x1":107,"y1":100,"x2":107,"y2":116},{"id":"tick-4","type":"segment","x1":131,"y1":100,"x2":131,"y2":116},{"id":"tick-5","type":"segment","x1":155,"y1":100,"x2":155,"y2":116},{"id":"tick-6","type":"segment","x1":179,"y1":100,"x2":179,"y2":116},{"id":"tick-7","type":"segment","x1":203,"y1":100,"x2":203,"y2":116},{"id":"tick-8","type":"segment","x1":227,"y1":100,"x2":227,"y2":116},{"id":"tick-9","type":"segment","x1":251,"y1":100,"x2":251,"y2":116},{"id":"tick-10","type":"segment","x1":275,"y1":100,"x2":275,"y2":116},{"id":"tick-11","type":"segment","x1":299,"y1":100,"x2":299,"y2":116},{"id":"tick-12","type":"segment","x1":323,"y1":100,"x2":323,"y2":116},{"id":"number-0","type":"segment","x1":24,"y1":144,"x2":24.25,"y2":144,"label":"0"},{"id":"number-1","type":"segment","x1":48,"y1":144,"x2":48.25,"y2":144,"label":"1"},{"id":"number-2","type":"segment","x1":72,"y1":144,"x2":72.25,"y2":144,"label":"2"},{"id":"number-3","type":"segment","x1":96,"y1":144,"x2":96.25,"y2":144,"label":"3"},{"id":"number-4","type":"segment","x1":120,"y1":144,"x2":120.25,"y2":144,"label":"4"},{"id":"number-5","type":"segment","x1":144,"y1":144,"x2":144.25,"y2":144,"label":"5"},{"id":"number-6","type":"segment","x1":168,"y1":144,"x2":168.25,"y2":144,"label":"6"},{"id":"number-7","type":"segment","x1":192,"y1":144,"x2":192.25,"y2":144,"label":"7"},{"id":"number-8","type":"segment","x1":216,"y1":144,"x2":216.25,"y2":144,"label":"8"},{"id":"number-9","type":"segment","x1":240,"y1":144,"x2":240.25,"y2":144,"label":"9"},{"id":"number-10","type":"segment","x1":260,"y1":144,"x2":260.25,"y2":144,"label":"10"},{"id":"number-11","type":"segment","x1":284,"y1":144,"x2":284.25,"y2":144,"label":"11"},{"id":"number-12","type":"segment","x1":308,"y1":144,"x2":308.25,"y2":144,"label":"12"},{"id":"unit","type":"segment","x1":332,"y1":144,"x2":332.25,"y2":144,"label":"cm"},{"id":"pencil-1","type":"polygon","points":[{"x":107,"y":18},{"x":289,"y":18},{"x":299,"y":23},{"x":289,"y":28},{"x":107,"y":28}]},{"id":"pencil-2","type":"polygon","points":[{"x":59,"y":55},{"x":193,"y":55},{"x":203,"y":60},{"x":193,"y":65},{"x":59,"y":65}]},{"id":"first-start","type":"segment","x1":107,"y1":29,"x2":107,"y2":100},{"id":"first-end","type":"segment","x1":299,"y1":29,"x2":299,"y2":100},{"id":"second-start","type":"segment","x1":59,"y1":66,"x2":59,"y2":100},{"id":"second-end","type":"segment","x1":203,"y1":66,"x2":203,"y2":100}],"altTextAr":"مسطرة بالسنتيمتر؛ القلم الأول بين 3 و11، والثاني بين 1 و7.","altTextEn":"Centimetre ruler; first pencil extends from 3 to 11, second from 1 to 7."},"options":[{"value":"4","correct":false},{"value":"8","correct":false},{"value":"2","correct":true},{"value":"14","correct":false}]},{"id":1822,"scene":{"schemaVersion":1,"viewport":{"width":560,"height":160},"objects":[{"id":"ruler","type":"polygon","points":[{"x":25,"y":95},{"x":525,"y":95},{"x":525,"y":145},{"x":25,"y":145}]},{"id":"tick-0","type":"segment","x1":35,"y1":95,"x2":35,"y2":111},{"id":"tick-1","type":"segment","x1":59,"y1":95,"x2":59,"y2":104},{"id":"tick-2","type":"segment","x1":83,"y1":95,"x2":83,"y2":104},{"id":"tick-3","type":"segment","x1":107,"y1":95,"x2":107,"y2":104},{"id":"tick-4","type":"segment","x1":131,"y1":95,"x2":131,"y2":104},{"id":"tick-5","type":"segment","x1":155,"y1":95,"x2":155,"y2":111},{"id":"tick-6","type":"segment","x1":179,"y1":95,"x2":179,"y2":104},{"id":"tick-7","type":"segment","x1":203,"y1":95,"x2":203,"y2":104},{"id":"tick-8","type":"segment","x1":227,"y1":95,"x2":227,"y2":104},{"id":"tick-9","type":"segment","x1":251,"y1":95,"x2":251,"y2":104},{"id":"tick-10","type":"segment","x1":275,"y1":95,"x2":275,"y2":111},{"id":"tick-11","type":"segment","x1":299,"y1":95,"x2":299,"y2":104},{"id":"tick-12","type":"segment","x1":323,"y1":95,"x2":323,"y2":104},{"id":"tick-13","type":"segment","x1":347,"y1":95,"x2":347,"y2":104},{"id":"tick-14","type":"segment","x1":371,"y1":95,"x2":371,"y2":104},{"id":"tick-15","type":"segment","x1":395,"y1":95,"x2":395,"y2":111},{"id":"tick-16","type":"segment","x1":419,"y1":95,"x2":419,"y2":104},{"id":"tick-17","type":"segment","x1":443,"y1":95,"x2":443,"y2":104},{"id":"tick-18","type":"segment","x1":467,"y1":95,"x2":467,"y2":104},{"id":"tick-19","type":"segment","x1":491,"y1":95,"x2":491,"y2":104},{"id":"tick-20","type":"segment","x1":515,"y1":95,"x2":515,"y2":111},{"id":"number-0","type":"segment","x1":24,"y1":139,"x2":24.25,"y2":139,"label":"0"},{"id":"number-5","type":"segment","x1":144,"y1":139,"x2":144.25,"y2":139,"label":"5"},{"id":"number-10","type":"segment","x1":260,"y1":139,"x2":260.25,"y2":139,"label":"10"},{"id":"number-15","type":"segment","x1":380,"y1":139,"x2":380.25,"y2":139,"label":"15"},{"id":"number-20","type":"segment","x1":500,"y1":139,"x2":500.25,"y2":139,"label":"20"},{"id":"unit","type":"segment","x1":524,"y1":139,"x2":524.25,"y2":139,"label":"cm"},{"id":"original-strip","type":"polygon","points":[{"x":131,"y":20},{"x":299,"y":20},{"x":299,"y":32},{"x":131,"y":32}]},{"id":"start-original","type":"segment","x1":131,"y1":32,"x2":131,"y2":95},{"id":"end-original","type":"segment","x1":299,"y1":32,"x2":299,"y2":95},{"id":"new-start","type":"point","x":251,"y":72},{"id":"new-start-guide","type":"segment","x1":251,"y1":76,"x2":251,"y2":95},{"id":"start-label","type":"segment","x1":240,"y1":66,"x2":240.25,"y2":66,"label":"A"}],"altTextAr":"شريط أصلي من 4 إلى 11 سم؛ علامة A تحدد بداية الشريط بعد تحريكه إلى 9 سم. النهاية الجديدة غير مرسومة.","altTextEn":"Original strip from 4 to 11 cm; marker A indicates the shifted start at 9 cm. The new endpoint is not drawn."},"options":[{"value":"7","correct":false},{"value":"20","correct":false},{"value":"16","correct":true},{"value":"14","correct":false}]},{"id":1863,"scene":{"schemaVersion":1,"viewport":{"width":440,"height":220},"objects":[{"id":"first-circle","type":"circle","cx":115,"cy":115,"r":80},{"id":"first-ray-0","type":"segment","x1":115,"y1":115,"x2":115,"y2":35},{"id":"first-ray-1","type":"segment","x1":115,"y1":115,"x2":184.2820323027551,"y2":155},{"id":"first-ray-2","type":"segment","x1":115,"y1":115,"x2":45.71796769724493,"y2":155.00000000000003},{"id":"first-label-0","type":"segment","x1":151.11178196587346,"y1":95.79999999999998,"x2":151.36178196587346,"y2":95.79999999999998,"label":"0"},{"id":"first-label-1","type":"segment","x1":104,"y1":177.4,"x2":104.25,"y2":177.4,"label":"3"},{"id":"first-label-2","type":"segment","x1":56.88821803412654,"y1":95.79999999999998,"x2":57.13821803412654,"y2":95.79999999999998,"label":"5"},{"id":"first-pivot","type":"point","x":115,"y":115},{"id":"second-circle","type":"circle","cx":325,"cy":115,"r":80},{"id":"second-ray-0","type":"segment","x1":325,"y1":115,"x2":325,"y2":35},{"id":"second-ray-1","type":"segment","x1":325,"y1":115,"x2":394.2820323027551,"y2":155},{"id":"second-ray-2","type":"segment","x1":325,"y1":115,"x2":255.71796769724494,"y2":155.00000000000003},{"id":"second-label-0","type":"segment","x1":361.11178196587343,"y1":95.79999999999998,"x2":361.36178196587343,"y2":95.79999999999998,"label":"0"},{"id":"second-label-1","type":"segment","x1":314,"y1":177.4,"x2":314.25,"y2":177.4,"label":"2"},{"id":"second-label-2","type":"segment","x1":266.88821803412657,"y1":95.79999999999998,"x2":267.13821803412657,"y2":95.79999999999998,"label":"5"},{"id":"second-pivot","type":"point","x":325,"y":115},{"id":"first-name","type":"segment","x1":104,"y1":30,"x2":104.25,"y2":30,"label":"1"},{"id":"second-name","type":"segment","x1":314,"y1":30,"x2":314.25,"y2":30,"label":"2"}],"altTextAr":"قرصان تخطيطيان؛ الأول يحمل 0 و3 و5 والثاني 0 و2 و5. الرسم لا يحدد احتمالات النتائج.","altTextEn":"Two schematic spinners: first labeled 0, 3, 5; second 0, 2, 5. The drawing does not specify outcome probabilities."},"options":[{"value":"9","correct":false},{"value":"8","correct":false},{"value":"6","correct":false},{"value":"7","correct":true}]},{"id":1990,"scene":{"schemaVersion":1,"viewport":{"width":440,"height":140},"objects":[{"id":"ruler","type":"polygon","points":[{"x":25,"y":72},{"x":405,"y":72},{"x":405,"y":122},{"x":25,"y":122}]},{"id":"tick-0","type":"segment","x1":35,"y1":72,"x2":35,"y2":88},{"id":"tick-1","type":"segment","x1":59,"y1":72,"x2":59,"y2":81},{"id":"tick-2","type":"segment","x1":83,"y1":72,"x2":83,"y2":81},{"id":"tick-3","type":"segment","x1":107,"y1":72,"x2":107,"y2":81},{"id":"tick-4","type":"segment","x1":131,"y1":72,"x2":131,"y2":81},{"id":"tick-5","type":"segment","x1":155,"y1":72,"x2":155,"y2":88},{"id":"tick-6","type":"segment","x1":179,"y1":72,"x2":179,"y2":81},{"id":"tick-7","type":"segment","x1":203,"y1":72,"x2":203,"y2":81},{"id":"tick-8","type":"segment","x1":227,"y1":72,"x2":227,"y2":81},{"id":"tick-9","type":"segment","x1":251,"y1":72,"x2":251,"y2":81},{"id":"tick-10","type":"segment","x1":275,"y1":72,"x2":275,"y2":88},{"id":"tick-11","type":"segment","x1":299,"y1":72,"x2":299,"y2":81},{"id":"tick-12","type":"segment","x1":323,"y1":72,"x2":323,"y2":81},{"id":"tick-13","type":"segment","x1":347,"y1":72,"x2":347,"y2":81},{"id":"tick-14","type":"segment","x1":371,"y1":72,"x2":371,"y2":81},{"id":"tick-15","type":"segment","x1":395,"y1":72,"x2":395,"y2":88},{"id":"number-0","type":"segment","x1":24,"y1":116,"x2":24.25,"y2":116,"label":"0"},{"id":"number-5","type":"segment","x1":144,"y1":116,"x2":144.25,"y2":116,"label":"5"},{"id":"number-10","type":"segment","x1":260,"y1":116,"x2":260.25,"y2":116,"label":"10"},{"id":"number-15","type":"segment","x1":380,"y1":116,"x2":380.25,"y2":116,"label":"15"},{"id":"unit","type":"segment","x1":404,"y1":116,"x2":404.25,"y2":116,"label":"cm"},{"id":"pencil","type":"polygon","points":[{"x":35,"y":21},{"x":337,"y":21},{"x":347,"y":26},{"x":337,"y":31},{"x":35,"y":31}]},{"id":"start","type":"segment","x1":35,"y1":31,"x2":35,"y2":72},{"id":"end","type":"segment","x1":347,"y1":31,"x2":347,"y2":72}],"altTextAr":"مسطرة بعلامة عند كل سنتيمتر، وأرقام عند 0 و5 و10 و15 فقط. القلم يبدأ عند الصفر وينتهي عند العلامة الثالثة بعد 10.","altTextEn":"Ruler with centimetre ticks and labels only at 0, 5, 10 and 15. Pencil starts at zero and ends at the third tick after 10."},"options":[{"value":"10","correct":false},{"value":"12","correct":false},{"value":"13","correct":true},{"value":"15","correct":false}]},{"id":2179,"scene":{"schemaVersion":1,"viewport":{"width":360,"height":250},"objects":[{"id":"wheel-circle","type":"circle","cx":180,"cy":125,"r":108},{"id":"wheel-ray-0","type":"segment","x1":180,"y1":125,"x2":180,"y2":17},{"id":"wheel-ray-1","type":"segment","x1":180,"y1":125,"x2":243.4808072475871,"y2":37.62616460750567},{"id":"wheel-ray-2","type":"segment","x1":180,"y1":125,"x2":282.7141037598766,"y2":91.62616460750567},{"id":"wheel-ray-3","type":"segment","x1":180,"y1":125,"x2":282.7141037598766,"y2":158.3738353924943},{"id":"wheel-ray-4","type":"segment","x1":180,"y1":125,"x2":243.4808072475871,"y2":212.3738353924943},{"id":"wheel-ray-5","type":"segment","x1":180,"y1":125,"x2":180,"y2":233},{"id":"wheel-ray-6","type":"segment","x1":180,"y1":125,"x2":116.51919275241292,"y2":212.37383539249436},{"id":"wheel-ray-7","type":"segment","x1":180,"y1":125,"x2":77.28589624012342,"y2":158.37383539249433},{"id":"wheel-ray-8","type":"segment","x1":180,"y1":125,"x2":77.2858962401234,"y2":91.6261646075057},{"id":"wheel-ray-9","type":"segment","x1":180,"y1":125,"x2":116.51919275241288,"y2":37.626164607505686},{"id":"wheel-label-0","type":"segment","x1":191.69420806689615,"y1":63.15440944328391,"x2":191.94420806689615,"y2":63.15440944328391,"label":"1"},{"id":"wheel-label-1","type":"segment","x1":228.41420806689615,"y1":89.83305107164077,"x2":228.66420806689615,"y2":89.83305107164077,"label":"2"},{"id":"wheel-label-2","type":"segment","x1":242.44,"y1":133,"x2":242.69,"y2":133,"label":"3"},{"id":"wheel-label-3","type":"segment","x1":228.41420806689615,"y1":176.16694892835923,"x2":228.66420806689615,"y2":176.16694892835923,"label":"4"},{"id":"wheel-label-4","type":"segment","x1":191.69420806689615,"y1":202.8455905567161,"x2":191.94420806689615,"y2":202.8455905567161,"label":"5"},{"id":"wheel-label-5","type":"segment","x1":146.30579193310382,"y1":202.8455905567161,"x2":146.55579193310382,"y2":202.8455905567161,"label":"6"},{"id":"wheel-label-6","type":"segment","x1":109.58579193310385,"y1":176.16694892835923,"x2":109.83579193310385,"y2":176.16694892835923,"label":"7"},{"id":"wheel-label-7","type":"segment","x1":95.55999999999999,"y1":133,"x2":95.80999999999999,"y2":133,"label":"8"},{"id":"wheel-label-8","type":"segment","x1":109.58579193310385,"y1":89.83305107164078,"x2":109.83579193310385,"y2":89.83305107164078,"label":"9"},{"id":"wheel-label-9","type":"segment","x1":142.30579193310385,"y1":63.15440944328391,"x2":142.55579193310385,"y2":63.15440944328391,"label":"10"},{"id":"wheel-pivot","type":"point","x":180,"y":125}],"altTextAr":"قرص مقسّم إلى عشرة قطاعات متساوية، مرقمة من 1 إلى 10، دون تمييز أي قطاع.","altTextEn":"Spinner divided into ten equal sectors numbered 1 through 10, with none highlighted."},"options":[{"value":"\\frac15","correct":false},{"value":"\\frac25","correct":true},{"value":"\\frac35","correct":false},{"value":"\\frac45","correct":false}]},{"id":2238,"scene":{"schemaVersion":1,"viewport":{"width":440,"height":220},"objects":[{"id":"wheel-circle","type":"circle","cx":315,"cy":110,"r":88},{"id":"wheel-ray-0","type":"segment","x1":315,"y1":110,"x2":315,"y2":22},{"id":"wheel-ray-1","type":"segment","x1":315,"y1":110,"x2":391.21023553303064,"y2":153.99999999999997},{"id":"wheel-ray-2","type":"segment","x1":315,"y1":110,"x2":238.78976446696942,"y2":154.00000000000006},{"id":"wheel-label-0","type":"segment","x1":355.8229601624608,"y1":88.07999999999998,"x2":356.0729601624608,"y2":88.07999999999998,"label":"1"},{"id":"wheel-label-1","type":"segment","x1":304,"y1":177.84,"x2":304.25,"y2":177.84,"label":"2"},{"id":"wheel-label-2","type":"segment","x1":252.1770398375392,"y1":88.07999999999998,"x2":252.4270398375392,"y2":88.07999999999998,"label":"3"},{"id":"wheel-pivot","type":"point","x":315,"y":110},{"id":"coin-H","type":"circle","cx":62,"cy":100,"r":36},{"id":"coin-T","type":"circle","cx":155,"cy":100,"r":36},{"id":"heads","type":"segment","x1":51,"y1":113,"x2":51.25,"y2":113,"label":"H"},{"id":"tails","type":"segment","x1":144,"y1":113,"x2":144.25,"y2":113,"label":"T"}],"altTextAr":"وجها قطعة نقدية ممثلان بالحرفين H وT، وقرص تخطيطي يحمل 1 و2 و3.","altTextEn":"Two faces of a coin represented by H and T, and a schematic spinner labeled 1, 2, 3."},"options":[{"value":"2","correct":false},{"value":"3","correct":false},{"value":"4","correct":true},{"value":"6","correct":false}]},{"id":2441,"scene":{"schemaVersion":1,"viewport":{"width":360,"height":250},"objects":[{"id":"wheel-circle","type":"circle","cx":180,"cy":125,"r":108},{"id":"wheel-ray-0","type":"segment","x1":180,"y1":125,"x2":180,"y2":17},{"id":"wheel-ray-1","type":"segment","x1":180,"y1":125,"x2":273.5307436087194,"y2":70.99999999999999},{"id":"wheel-ray-2","type":"segment","x1":180,"y1":125,"x2":273.5307436087194,"y2":178.99999999999997},{"id":"wheel-ray-3","type":"segment","x1":180,"y1":125,"x2":180,"y2":233},{"id":"wheel-ray-4","type":"segment","x1":180,"y1":125,"x2":86.46925639128065,"y2":179.00000000000006},{"id":"wheel-ray-5","type":"segment","x1":180,"y1":125,"x2":86.46925639128064,"y2":70.99999999999999},{"id":"wheel-label-0","type":"segment","x1":205.72,"y1":69.39909434607081,"x2":205.97,"y2":69.39909434607081,"label":"1"},{"id":"wheel-label-1","type":"segment","x1":242.44,"y1":133,"x2":242.69,"y2":133,"label":"2"},{"id":"wheel-label-2","type":"segment","x1":205.72,"y1":196.6009056539292,"x2":205.97,"y2":196.6009056539292,"label":"3"},{"id":"wheel-label-3","type":"segment","x1":132.27999999999997,"y1":196.60090565392917,"x2":132.52999999999997,"y2":196.60090565392917,"label":"4"},{"id":"wheel-label-4","type":"segment","x1":95.55999999999999,"y1":133,"x2":95.80999999999999,"y2":133,"label":"5"},{"id":"wheel-label-5","type":"segment","x1":132.27999999999997,"y1":69.39909434607083,"x2":132.52999999999997,"y2":69.39909434607083,"label":"6"},{"id":"wheel-pivot","type":"point","x":180,"y":125}],"altTextAr":"قرص بستة قطاعات متساوية، مرقمة من 1 إلى 6، دون تمييز أي قطاع.","altTextEn":"Spinner with six equal sectors numbered 1 to 6, none highlighted."},"options":[{"value":"0","correct":false},{"value":"\\frac16","correct":true},{"value":"\\frac13","correct":false},{"value":"\\frac12","correct":false}]},{"id":1734,"scene":{"schemaVersion":1,"viewport":{"width":360,"height":220},"objects":[{"id":"pentagon","type":"polygon","points":[{"x":144.7328848624516,"y":86.45898033750315},{"x":215.2671151375484,"y":86.45898033750315},{"x":237.06339097770922,"y":153.54101966249684},{"x":180,"y":195},{"x":122.93660902229078,"y":153.54101966249686}]},{"id":"equilateral","type":"polygon","points":[{"x":144.7328848624516,"y":86.45898033750315},{"x":215.2671151375484,"y":86.45898033750315},{"x":180,"y":25.37454508288789}]}],"altTextAr":"خماسي منتظم يتشارك ضلعه العلوي بالكامل مع مثلث متساوي الأضلاع خارجه.","altTextEn":"Regular pentagon with an equilateral triangle attached externally along its entire upper side."},"options":[{"value":"1080","correct":false},{"value":"900","correct":false},{"value":"540","correct":false},{"value":"720","correct":true}]},{"id":1900,"scene":{"schemaVersion":1,"viewport":{"width":360,"height":260},"objects":[{"id":"card","type":"polygon","points":[{"x":60,"y":45},{"x":300,"y":45},{"x":300,"y":225},{"x":60,"y":225}]},{"id":"triangle","type":"polygon","points":[{"x":60,"y":225},{"x":150,"y":45},{"x":300,"y":165}]},{"id":"width-dimension","type":"segment","x1":60,"y1":250,"x2":300,"y2":250,"label":"8 cm"},{"id":"height-dimension","type":"segment","x1":20,"y1":225,"x2":20,"y2":45,"label":"6 cm"},{"id":"top-dimension","type":"segment","x1":60,"y1":24,"x2":150,"y2":24,"label":"3 cm"},{"id":"right-dimension","type":"segment","x1":310,"y1":225,"x2":310,"y2":165,"label":"2 cm"}],"altTextAr":"بطاقة مستطيلة 8 × 6 سم، ورؤوس المثلث عند الركن السفلي الأيسر، وعلى الحافة العليا على بعد 3 سم من اليسار، وعلى الحافة اليمنى على ارتفاع 2 سم من الأسفل.","altTextEn":"An 8 by 6 cm card with triangle vertices at the bottom-left corner, 3 cm from the left on the top edge, and 2 cm above the bottom on the right edge."},"options":[{"value":"24","correct":false},{"value":"27","correct":false},{"value":"21","correct":true},{"value":"31","correct":false}]},{"id":2944,"scene":{"schemaVersion":1,"viewport":{"width":360,"height":230},"objects":[{"id":"whole-triangle","type":"polygon","points":[{"x":180,"y":25},{"x":70,"y":205},{"x":290,"y":205}]},{"id":"mid-segment","type":"segment","x1":125,"y1":115,"x2":235,"y2":115}],"altTextAr":"مثلث مساحته 80 سم²، وقطعة تصل منتصفي الضلعين المائلين، وتفصل مثلثاً صغيراً أعلى شبه منحرف.","altTextEn":"Triangle of area 80 square cm with a segment joining the midpoints of the sloping sides, separating a smaller triangle above a trapezoid."},"options":[{"value":"40","correct":false},{"value":"20","correct":false},{"value":"60","correct":true},{"value":"70","correct":false}]},{"id":2966,"scene":{"schemaVersion":1,"viewport":{"width":360,"height":230},"objects":[{"id":"square","type":"polygon","points":[{"x":130,"y":105},{"x":230,"y":105},{"x":230,"y":205},{"x":130,"y":205}]},{"id":"triangle","type":"polygon","points":[{"x":130,"y":105},{"x":230,"y":105},{"x":180,"y":18.397459621556138}]}],"altTextAr":"مربع ومثلث متساوي الأضلاع خارجه يتشاركان ضلعاً كاملاً.","altTextEn":"Square and external equilateral triangle sharing one full side."},"options":[{"value":"7","correct":false},{"value":"6","correct":false},{"value":"5","correct":true},{"value":"4","correct":false}]},{"id":3014,"scene":{"schemaVersion":1,"viewport":{"width":360,"height":180},"objects":[{"id":"remaining","type":"polygon","points":[{"x":80,"y":35},{"x":240,"y":35},{"x":280,"y":75},{"x":280,"y":145},{"x":80,"y":145}]}],"altTextAr":"مستطيل أزيلت زاويته العلوية اليمنى بقطع مائل بين ضلعين متجاورين.","altTextEn":"Rectangle with its upper-right corner removed by an oblique cut between adjacent sides."},"options":[{"value":"3","correct":false},{"value":"4","correct":false},{"value":"5","correct":true},{"value":"6","correct":false}]},{"id":3139,"scene":{"schemaVersion":1,"viewport":{"width":360,"height":180},"objects":[{"id":"rectangle","type":"polygon","points":[{"x":70,"y":40},{"x":290,"y":40},{"x":290,"y":140},{"x":70,"y":140}]}],"altTextAr":"مستطيل أفقي، ضلعه العلوي أطول من الضلع الأيسر.","altTextEn":"Horizontal rectangle with top side longer than left side."},"options":[{"value":"A","correct":false},{"value":"B","correct":false},{"value":"C","correct":true},{"value":"D","correct":false}]},{"id":3140,"scene":{"schemaVersion":1,"viewport":{"width":450,"height":170},"objects":[{"id":"triangle-1","type":"polygon","points":[{"x":47.5,"y":40},{"x":15,"y":105},{"x":80,"y":105}]},{"id":"square","type":"polygon","points":[{"x":103,"y":40},{"x":168,"y":40},{"x":168,"y":105},{"x":103,"y":105}]},{"id":"circle","type":"circle","cx":215,"cy":72.5,"r":32.5},{"id":"triangle-2","type":"polygon","points":[{"x":294.5,"y":40},{"x":262,"y":105},{"x":327,"y":105}]},{"id":"rectangle","type":"polygon","points":[{"x":350,"y":50},{"x":435,"y":50},{"x":435,"y":95},{"x":350,"y":95}]}],"altTextAr":"خمسة أشكال منفصلة: مثلث ومربع ودائرة ومثلث ومستطيل غير مربع.","altTextEn":"Five separate shapes: triangle, square, circle, triangle and non-square rectangle."},"options":[{"value":"1","correct":false},{"value":"2","correct":true},{"value":"3","correct":false},{"value":"5","correct":false}]},{"id":3156,"scene":{"schemaVersion":1,"viewport":{"width":360,"height":180},"objects":[{"id":"semicircle","type":"angle","cx":180,"cy":135,"radius":100,"startDegrees":0,"endDegrees":180},{"id":"diameter","type":"segment","x1":80,"y1":135,"x2":280,"y2":135}],"altTextAr":"نصف دائرة بحد مستقيم على القطر وقوس نصف دائري.","altTextEn":"Semicircle with a straight diameter and a semicircular arc."},"options":[{"value":"(0,1)","correct":false},{"value":"(1,0)","correct":false},{"value":"(1,1)","correct":true},{"value":"(2,1)","correct":false}]},{"id":60,"scene":{"schemaVersion":1,"viewport":{"width":360,"height":250},"objects":[{"id":"horizontal","type":"segment","x1":50,"y1":125,"x2":310,"y2":125},{"id":"oblique","type":"segment","x1":134.60095002604533,"y1":35.89934758116321,"x2":225.39904997395467,"y2":214.10065241883677},{"id":"known","type":"segment","x1":204,"y1":83,"x2":204.25,"y2":83,"label":"117°"},{"id":"unknown","type":"segment","x1":116,"y1":168,"x2":116.25,"y2":168,"label":"?"}],"altTextAr":"مستقيمان متقاطعان، الزاوية بين الشعاع الأفقي المتجه يميناً والشعاع المائل إلى أعلى اليسار معلّمة بـ117°، والزاوية المقابلة لها بعلامة استفهام.","altTextEn":"Two intersecting lines; the angle between the rightward horizontal ray and the upper-left oblique ray is labeled 117°, and its vertically opposite angle is marked with a question mark."},"options":[{"value":"117","correct":true},{"value":"63","correct":false},{"value":"90","correct":false},{"value":"73","correct":false}]},{"id":2104,"scene":{"schemaVersion":1,"viewport":{"width":420,"height":260},"objects":[{"id":"label-A","type":"segment","x1":30,"y1":30,"x2":30.25,"y2":30,"label":"A"},{"id":"outer-A","type":"polygon","points":[{"x":30,"y":40},{"x":170,"y":40},{"x":170,"y":95},{"x":30,"y":95}]},{"id":"A-division-0","type":"segment","x1":65,"y1":40,"x2":65,"y2":95},{"id":"A-division-1","type":"segment","x1":100,"y1":40,"x2":100,"y2":95},{"id":"A-division-2","type":"segment","x1":135,"y1":40,"x2":135,"y2":95},{"id":"label-B","type":"segment","x1":230,"y1":30,"x2":230.25,"y2":30,"label":"B"},{"id":"outer-B","type":"polygon","points":[{"x":230,"y":40},{"x":370,"y":40},{"x":370,"y":95},{"x":230,"y":95}]},{"id":"B-division-0","type":"segment","x1":276.6666666666667,"y1":40,"x2":276.6666666666667,"y2":95},{"id":"B-division-1","type":"segment","x1":323.3333333333333,"y1":40,"x2":323.3333333333333,"y2":95},{"id":"label-C","type":"segment","x1":30,"y1":145,"x2":30.25,"y2":145,"label":"C"},{"id":"outer-C","type":"polygon","points":[{"x":30,"y":155},{"x":170,"y":155},{"x":170,"y":210},{"x":30,"y":210}]},{"id":"C-division-0","type":"segment","x1":50,"y1":155,"x2":50,"y2":210},{"id":"C-division-1","type":"segment","x1":70,"y1":155,"x2":70,"y2":210},{"id":"C-division-2","type":"segment","x1":90,"y1":155,"x2":90,"y2":210},{"id":"label-D","type":"segment","x1":230,"y1":145,"x2":230.25,"y2":145,"label":"D"},{"id":"outer-D","type":"polygon","points":[{"x":230,"y":155},{"x":370,"y":155},{"x":370,"y":210},{"x":230,"y":210}]},{"id":"D-division-0","type":"segment","x1":300,"y1":155,"x2":300,"y2":210}],"altTextAr":"أربعة مستطيلات متطابقة: A مقسّم إلى أربعة أجزاء متساوية، B إلى ثلاثة متساوية، C إلى أربعة أحدها أكبر، D إلى نصفين متساويين.","altTextEn":"Four identical rectangles: A divided into four equal parts, B three equal parts, C four parts with one larger, D two equal halves."},"options":[{"value":"A","correct":true},{"value":"B","correct":false},{"value":"C","correct":false},{"value":"D","correct":false}]},{"id":3157,"scene":{"schemaVersion":1,"viewport":{"width":420,"height":260},"objects":[{"id":"label-A","type":"segment","x1":30,"y1":30,"x2":30.25,"y2":30,"label":"A"},{"id":"A-tile-0","type":"polygon","points":[{"x":30,"y":40},{"x":54,"y":40},{"x":54,"y":64},{"x":30,"y":64}]},{"id":"A-tile-1","type":"polygon","points":[{"x":54,"y":40},{"x":78,"y":40},{"x":78,"y":64},{"x":54,"y":64}]},{"id":"A-tile-2","type":"polygon","points":[{"x":30,"y":64},{"x":54,"y":64},{"x":54,"y":88},{"x":30,"y":88}]},{"id":"label-B","type":"segment","x1":230,"y1":30,"x2":230.25,"y2":30,"label":"B"},{"id":"B-tile-0","type":"polygon","points":[{"x":230,"y":40},{"x":254,"y":40},{"x":254,"y":64},{"x":230,"y":64}]},{"id":"B-tile-1","type":"polygon","points":[{"x":254,"y":40},{"x":278,"y":40},{"x":278,"y":64},{"x":254,"y":64}]},{"id":"B-tile-2","type":"polygon","points":[{"x":278,"y":40},{"x":302,"y":40},{"x":302,"y":64},{"x":278,"y":64}]},{"id":"label-C","type":"segment","x1":30,"y1":145,"x2":30.25,"y2":145,"label":"C"},{"id":"C-tile-0","type":"polygon","points":[{"x":30,"y":155},{"x":54,"y":155},{"x":54,"y":179},{"x":30,"y":179}]},{"id":"C-tile-1","type":"polygon","points":[{"x":64,"y":155},{"x":88,"y":155},{"x":88,"y":179},{"x":64,"y":179}]},{"id":"C-tile-2","type":"polygon","points":[{"x":98,"y":155},{"x":122,"y":155},{"x":122,"y":179},{"x":98,"y":179}]},{"id":"label-D","type":"segment","x1":230,"y1":145,"x2":230.25,"y2":145,"label":"D"},{"id":"D-tile-0","type":"polygon","points":[{"x":230,"y":155},{"x":254,"y":155},{"x":254,"y":179},{"x":230,"y":179}]},{"id":"D-tile-1","type":"polygon","points":[{"x":254,"y":179},{"x":278,"y":179},{"x":278,"y":203},{"x":254,"y":203}]},{"id":"D-tile-2","type":"polygon","points":[{"x":278,"y":203},{"x":302,"y":203},{"x":302,"y":227},{"x":278,"y":227}]}],"altTextAr":"أربع ترتيبات لثلاث بلاطات مربعة متطابقة: A شكل زاوية، B صف متصل، C بلاطات منفصلة، D تلامس عند الزوايا فقط.","altTextEn":"Four arrangements of three identical square tiles: A L-shaped, B one connected row, C separated, D corner contact only."},"options":[{"value":"A","correct":false},{"value":"B","correct":true},{"value":"C","correct":false},{"value":"D","correct":false}]},{"id":3174,"scene":{"schemaVersion":1,"viewport":{"width":420,"height":260},"objects":[{"id":"label-A","type":"segment","x1":30,"y1":30,"x2":30.25,"y2":30,"label":"A"},{"id":"A-first","type":"polygon","points":[{"x":30,"y":40},{"x":90,"y":40},{"x":90,"y":70},{"x":30,"y":70}]},{"id":"A-second","type":"polygon","points":[{"x":90,"y":40},{"x":150,"y":40},{"x":150,"y":70},{"x":90,"y":70}]},{"id":"label-B","type":"segment","x1":230,"y1":30,"x2":230.25,"y2":30,"label":"B"},{"id":"B-first","type":"polygon","points":[{"x":230,"y":40},{"x":290,"y":40},{"x":290,"y":70},{"x":230,"y":70}]},{"id":"B-second","type":"polygon","points":[{"x":230,"y":70},{"x":290,"y":70},{"x":290,"y":100},{"x":230,"y":100}]},{"id":"label-C","type":"segment","x1":30,"y1":145,"x2":30.25,"y2":145,"label":"C"},{"id":"C-first","type":"polygon","points":[{"x":30,"y":155},{"x":90,"y":155},{"x":90,"y":185},{"x":30,"y":185}]},{"id":"C-second","type":"polygon","points":[{"x":90,"y":185},{"x":150,"y":185},{"x":150,"y":215},{"x":90,"y":215}]},{"id":"label-D","type":"segment","x1":230,"y1":145,"x2":230.25,"y2":145,"label":"D"},{"id":"D-first","type":"polygon","points":[{"x":230,"y":155},{"x":290,"y":155},{"x":290,"y":185},{"x":230,"y":185}]},{"id":"D-second","type":"polygon","points":[{"x":305,"y":155},{"x":365,"y":155},{"x":365,"y":185},{"x":305,"y":185}]}],"altTextAr":"أربعة ترتيبات لمستطيلين متطابقين طول كل منهما ضعف عرضه: A تلامس الضلعين القصيرين، B تلامس الضلعين الطويلين، C تلامس زاوية، D فراغ بينهما.","altTextEn":"Four arrangements of identical 2:1 rectangles: A short-side contact, B long-side contact, C corner contact, D a gap."},"options":[{"value":"A","correct":false},{"value":"B","correct":true},{"value":"C","correct":false},{"value":"D","correct":false}]},{"id":3311,"scene":{"schemaVersion":1,"viewport":{"width":380,"height":250},"objects":[{"id":"base","type":"segment","x1":75,"y1":200,"x2":325,"y2":200,"label":"10 cm"},{"id":"parallel","type":"segment","x1":35,"y1":50,"x2":345,"y2":50},{"id":"original","type":"polygon","points":[{"x":75,"y":200},{"x":125,"y":50},{"x":325,"y":200}]},{"id":"moved","type":"polygon","points":[{"x":75,"y":200},{"x":275,"y":50},{"x":325,"y":200}]},{"id":"height","type":"segment","x1":50,"y1":50,"x2":50,"y2":200,"label":"6 cm"},{"id":"first-apex","type":"segment","x1":110,"y1":43,"x2":110.25,"y2":43,"label":"P"},{"id":"second-apex","type":"segment","x1":260,"y1":43,"x2":260.25,"y2":43,"label":"Q"}],"altTextAr":"مثلثان يشتركان في قاعدة طولها 10 سم، ورأساهما P وQ على خط موازٍ للقاعدة يبعد عنها عمودياً 6 سم.","altTextEn":"Two triangles share a 10 cm base; their apex positions P and Q lie on a parallel line 6 cm above the base."},"options":[{"value":"15","correct":false},{"value":"30","correct":true},{"value":"60","correct":false},{"value":"90","correct":false}]},{"id":2422,"scene":{"schemaVersion":1,"viewport":{"width":360,"height":250},"objects":[{"id":"edge-0","type":"segment","x1":75,"y1":85,"x2":245,"y2":85},{"id":"edge-1","type":"segment","x1":245,"y1":85,"x2":245,"y2":205},{"id":"edge-2","type":"segment","x1":245,"y1":205,"x2":75,"y2":205},{"id":"edge-3","type":"segment","x1":75,"y1":205,"x2":75,"y2":85},{"id":"edge-4","type":"segment","x1":120,"y1":45,"x2":290,"y2":45},{"id":"edge-5","type":"segment","x1":290,"y1":45,"x2":290,"y2":165},{"id":"edge-6-dash-0","type":"segment","x1":290,"y1":165,"x2":272.43333333333334,"y2":165},{"id":"edge-6-dash-1","type":"segment","x1":261.6666666666667,"y1":165,"x2":244.1,"y2":165},{"id":"edge-6-dash-2","type":"segment","x1":233.33333333333334,"y1":165,"x2":215.76666666666665,"y2":165},{"id":"edge-6-dash-3","type":"segment","x1":205,"y1":165,"x2":187.43333333333334,"y2":165},{"id":"edge-6-dash-4","type":"segment","x1":176.66666666666669,"y1":165,"x2":159.1,"y2":165},{"id":"edge-6-dash-5","type":"segment","x1":148.33333333333331,"y1":165,"x2":130.76666666666668,"y2":165},{"id":"edge-7-dash-0","type":"segment","x1":120,"y1":165,"x2":120,"y2":152.6},{"id":"edge-7-dash-1","type":"segment","x1":120,"y1":145,"x2":120,"y2":132.6},{"id":"edge-7-dash-2","type":"segment","x1":120,"y1":125,"x2":120,"y2":112.6},{"id":"edge-7-dash-3","type":"segment","x1":120,"y1":105,"x2":120,"y2":92.6},{"id":"edge-7-dash-4","type":"segment","x1":120,"y1":85,"x2":120,"y2":72.6},{"id":"edge-7-dash-5","type":"segment","x1":120,"y1":65,"x2":120,"y2":52.60000000000001},{"id":"edge-8","type":"segment","x1":75,"y1":85,"x2":120,"y2":45},{"id":"edge-9","type":"segment","x1":245,"y1":85,"x2":290,"y2":45},{"id":"edge-10","type":"segment","x1":245,"y1":205,"x2":290,"y2":165},{"id":"edge-11-dash-0","type":"segment","x1":75,"y1":205,"x2":79.65,"y2":200.86666666666667},{"id":"edge-11-dash-1","type":"segment","x1":82.5,"y1":198.33333333333334,"x2":87.15,"y2":194.2},{"id":"edge-11-dash-2","type":"segment","x1":90,"y1":191.66666666666666,"x2":94.65,"y2":187.53333333333333},{"id":"edge-11-dash-3","type":"segment","x1":97.5,"y1":185,"x2":102.15,"y2":180.86666666666667},{"id":"edge-11-dash-4","type":"segment","x1":105,"y1":178.33333333333334,"x2":109.65,"y2":174.2},{"id":"edge-11-dash-5","type":"segment","x1":112.5,"y1":171.66666666666666,"x2":117.15,"y2":167.53333333333333}],"altTextAr":"صندوق مستطيل مرسوم بمنظور، وحوافه المحجوبة بخطوط متقطعة.","altTextEn":"A rectangular box in perspective with hidden edges shown as dashed lines."},"options":[{"value":"2","correct":false},{"value":"3","correct":true},{"value":"6","correct":false},{"value":"12","correct":false}]},{"id":2628,"scene":{"schemaVersion":1,"viewport":{"width":390,"height":260},"objects":[{"id":"right-triangle","type":"polygon","points":[{"x":185,"y":180},{"x":235,"y":180},{"x":185,"y":60}]},{"id":"leg-known","type":"polygon","points":[{"x":235,"y":180},{"x":185,"y":180},{"x":185,"y":230},{"x":235,"y":230}]},{"id":"leg-unknown","type":"polygon","points":[{"x":185,"y":180},{"x":185,"y":60},{"x":65,"y":60},{"x":65,"y":180}]},{"id":"hypotenuse","type":"polygon","points":[{"x":185,"y":60},{"x":235,"y":180},{"x":355,"y":130},{"x":305,"y":10}]},{"id":"right-mark","type":"polygon","points":[{"x":185,"y":168},{"x":197,"y":168},{"x":197,"y":180},{"x":185,"y":180}]},{"id":"known-area","type":"segment","x1":188,"y1":213,"x2":188.25,"y2":213,"label":"25 cm²"},{"id":"other-area","type":"segment","x1":100,"y1":125,"x2":100.25,"y2":125,"label":"?"},{"id":"hyp-area","type":"segment","x1":260,"y1":90,"x2":260.25,"y2":90,"label":"169 cm²"}],"altTextAr":"مثلث قائم وثلاثة مربعات خارجية على أضلاعه؛ مساحة مربع الوتر 169 سم² ومربع إحدى الساقين 25 سم²، والمربع الآخر مجهول المساحة.","altTextEn":"A right triangle with exterior squares on its three sides; hypotenuse square area 169 cm², one leg square area 25 cm², and the other area unknown."},"options":[{"value":"144","correct":true},{"value":"12","correct":false},{"value":"194","correct":false},{"value":"156","correct":false}]},{"id":2710,"scene":{"schemaVersion":1,"viewport":{"width":360,"height":220},"objects":[{"id":"edge-0","type":"segment","x1":65,"y1":165,"x2":225,"y2":165},{"id":"edge-1","type":"segment","x1":225,"y1":165,"x2":295,"y2":110},{"id":"edge-2-dash-0","type":"segment","x1":295,"y1":110,"x2":278.4666666666667,"y2":110},{"id":"edge-2-dash-1","type":"segment","x1":268.3333333333333,"y1":110,"x2":251.8,"y2":110},{"id":"edge-2-dash-2","type":"segment","x1":241.66666666666669,"y1":110,"x2":225.13333333333333,"y2":110},{"id":"edge-2-dash-3","type":"segment","x1":215,"y1":110,"x2":198.46666666666664,"y2":110},{"id":"edge-2-dash-4","type":"segment","x1":188.33333333333334,"y1":110,"x2":171.8,"y2":110},{"id":"edge-2-dash-5","type":"segment","x1":161.66666666666666,"y1":110,"x2":145.13333333333333,"y2":110},{"id":"edge-3-dash-0","type":"segment","x1":135,"y1":110,"x2":127.76666666666667,"y2":115.68333333333334},{"id":"edge-3-dash-1","type":"segment","x1":123.33333333333333,"y1":119.16666666666667,"x2":116.1,"y2":124.85},{"id":"edge-3-dash-2","type":"segment","x1":111.66666666666667,"y1":128.33333333333334,"x2":104.43333333333334,"y2":134.01666666666668},{"id":"edge-3-dash-3","type":"segment","x1":100,"y1":137.5,"x2":92.76666666666667,"y2":143.18333333333334},{"id":"edge-3-dash-4","type":"segment","x1":88.33333333333334,"y1":146.66666666666666,"x2":81.1,"y2":152.35},{"id":"edge-3-dash-5","type":"segment","x1":76.66666666666666,"y1":155.83333333333334,"x2":69.43333333333334,"y2":161.51666666666665},{"id":"edge-4","type":"segment","x1":65,"y1":165,"x2":180,"y2":25},{"id":"edge-5","type":"segment","x1":225,"y1":165,"x2":180,"y2":25},{"id":"edge-6","type":"segment","x1":295,"y1":110,"x2":180,"y2":25},{"id":"edge-7-dash-0","type":"segment","x1":135,"y1":110,"x2":139.65,"y2":101.21666666666667},{"id":"edge-7-dash-1","type":"segment","x1":142.5,"y1":95.83333333333333,"x2":147.15,"y2":87.05},{"id":"edge-7-dash-2","type":"segment","x1":150,"y1":81.66666666666667,"x2":154.65,"y2":72.88333333333333},{"id":"edge-7-dash-3","type":"segment","x1":157.5,"y1":67.5,"x2":162.15,"y2":58.71666666666666},{"id":"edge-7-dash-4","type":"segment","x1":165,"y1":53.333333333333336,"x2":169.65,"y2":44.55},{"id":"edge-7-dash-5","type":"segment","x1":172.5,"y1":39.16666666666666,"x2":177.15,"y2":30.38333333333334}],"altTextAr":"هرم ذو قاعدة مربعة مرسومة بمنظور، والرأس فوقها؛ الحواف المحجوبة متقطعة.","altTextEn":"A square-based pyramid in perspective with an apex above the base and dashed hidden edges."},"options":[{"value":"5","correct":true},{"value":"4","correct":false},{"value":"6","correct":false},{"value":"8","correct":false}]},{"id":2967,"scene":{"schemaVersion":1,"viewport":{"width":360,"height":250},"objects":[{"id":"edge-0","type":"segment","x1":65,"y1":165,"x2":145,"y2":35},{"id":"edge-1","type":"segment","x1":145,"y1":35,"x2":225,"y2":165},{"id":"edge-2","type":"segment","x1":225,"y1":165,"x2":65,"y2":165},{"id":"edge-3-dash-0","type":"segment","x1":135,"y1":205,"x2":143.26666666666665,"y2":191.56666666666666},{"id":"edge-3-dash-1","type":"segment","x1":148.33333333333334,"y1":183.33333333333334,"x2":156.6,"y2":169.9},{"id":"edge-3-dash-2","type":"segment","x1":161.66666666666666,"y1":161.66666666666669,"x2":169.93333333333334,"y2":148.23333333333332},{"id":"edge-3-dash-3","type":"segment","x1":175,"y1":140,"x2":183.26666666666668,"y2":126.56666666666666},{"id":"edge-3-dash-4","type":"segment","x1":188.33333333333331,"y1":118.33333333333334,"x2":196.6,"y2":104.89999999999999},{"id":"edge-3-dash-5","type":"segment","x1":201.66666666666669,"y1":96.66666666666666,"x2":209.93333333333334,"y2":83.23333333333333},{"id":"edge-4-dash-0","type":"segment","x1":215,"y1":75,"x2":223.26666666666665,"y2":88.43333333333334},{"id":"edge-4-dash-1","type":"segment","x1":228.33333333333334,"y1":96.66666666666666,"x2":236.6,"y2":110.1},{"id":"edge-4-dash-2","type":"segment","x1":241.66666666666666,"y1":118.33333333333333,"x2":249.93333333333334,"y2":131.76666666666668},{"id":"edge-4-dash-3","type":"segment","x1":255,"y1":140,"x2":263.26666666666665,"y2":153.43333333333334},{"id":"edge-4-dash-4","type":"segment","x1":268.3333333333333,"y1":161.66666666666666,"x2":276.6,"y2":175.10000000000002},{"id":"edge-4-dash-5","type":"segment","x1":281.6666666666667,"y1":183.33333333333334,"x2":289.93333333333334,"y2":196.76666666666665},{"id":"edge-5","type":"segment","x1":295,"y1":205,"x2":135,"y2":205},{"id":"edge-6","type":"segment","x1":65,"y1":165,"x2":135,"y2":205},{"id":"edge-7","type":"segment","x1":145,"y1":35,"x2":215,"y2":75},{"id":"edge-8","type":"segment","x1":225,"y1":165,"x2":295,"y2":205}],"altTextAr":"منشور ثلاثي مرسوم بمنظور، قاعدتاه مثلثتان متطابقتان متصلتان بحواف.","altTextEn":"Triangular prism in perspective, with congruent triangular bases joined by edges."},"options":[{"value":"3","correct":false},{"value":"5","correct":false},{"value":"6","correct":true},{"value":"9","correct":false}]},{"id":2991,"scene":{"schemaVersion":1,"viewport":{"width":360,"height":230},"objects":[{"id":"starting-rectangle","type":"polygon","points":[{"x":65,"y":90},{"x":245,"y":90},{"x":245,"y":170},{"x":65,"y":170}]},{"id":"rotation-1","type":"segment","x1":260,"y1":80,"x2":282,"y2":94},{"id":"rotation-2","type":"segment","x1":282,"y1":94,"x2":290,"y2":116},{"id":"rotation-3","type":"segment","x1":290,"y1":116,"x2":282,"y2":138},{"id":"arrow-a","type":"segment","x1":282,"y1":138,"x2":278,"y2":125},{"id":"arrow-b","type":"segment","x1":282,"y1":138,"x2":295,"y2":133},{"id":"angle","type":"segment","x1":270,"y1":73,"x2":270.25,"y2":73,"label":"90°"}],"altTextAr":"مستطيل أفقي قبل الدوران، وسهم يشير إلى ربع دورة. الشكل بعد الدوران غير مرسوم.","altTextEn":"A horizontal rectangle before rotation, with an arrow indicating a quarter turn. The rotated result is not drawn."},"options":[{"value":"A","correct":true},{"value":"B","correct":false},{"value":"C","correct":false},{"value":"D","correct":false}]},{"id":2992,"scene":{"schemaVersion":1,"viewport":{"width":360,"height":250},"objects":[{"id":"edge-0","type":"segment","x1":65,"y1":165,"x2":145,"y2":35},{"id":"edge-1","type":"segment","x1":145,"y1":35,"x2":225,"y2":165},{"id":"edge-2","type":"segment","x1":225,"y1":165,"x2":65,"y2":165},{"id":"edge-3-dash-0","type":"segment","x1":135,"y1":205,"x2":143.26666666666665,"y2":191.56666666666666},{"id":"edge-3-dash-1","type":"segment","x1":148.33333333333334,"y1":183.33333333333334,"x2":156.6,"y2":169.9},{"id":"edge-3-dash-2","type":"segment","x1":161.66666666666666,"y1":161.66666666666669,"x2":169.93333333333334,"y2":148.23333333333332},{"id":"edge-3-dash-3","type":"segment","x1":175,"y1":140,"x2":183.26666666666668,"y2":126.56666666666666},{"id":"edge-3-dash-4","type":"segment","x1":188.33333333333331,"y1":118.33333333333334,"x2":196.6,"y2":104.89999999999999},{"id":"edge-3-dash-5","type":"segment","x1":201.66666666666669,"y1":96.66666666666666,"x2":209.93333333333334,"y2":83.23333333333333},{"id":"edge-4-dash-0","type":"segment","x1":215,"y1":75,"x2":223.26666666666665,"y2":88.43333333333334},{"id":"edge-4-dash-1","type":"segment","x1":228.33333333333334,"y1":96.66666666666666,"x2":236.6,"y2":110.1},{"id":"edge-4-dash-2","type":"segment","x1":241.66666666666666,"y1":118.33333333333333,"x2":249.93333333333334,"y2":131.76666666666668},{"id":"edge-4-dash-3","type":"segment","x1":255,"y1":140,"x2":263.26666666666665,"y2":153.43333333333334},{"id":"edge-4-dash-4","type":"segment","x1":268.3333333333333,"y1":161.66666666666666,"x2":276.6,"y2":175.10000000000002},{"id":"edge-4-dash-5","type":"segment","x1":281.6666666666667,"y1":183.33333333333334,"x2":289.93333333333334,"y2":196.76666666666665},{"id":"edge-5","type":"segment","x1":295,"y1":205,"x2":135,"y2":205},{"id":"edge-6","type":"segment","x1":65,"y1":165,"x2":135,"y2":205},{"id":"edge-7","type":"segment","x1":145,"y1":35,"x2":215,"y2":75},{"id":"edge-8","type":"segment","x1":225,"y1":165,"x2":295,"y2":205}],"altTextAr":"منشور ثلاثي مرسوم بمنظور، مع حواف القاعدتين والحواف الواصلة، والحواف المحجوبة متقطعة.","altTextEn":"Triangular prism in perspective showing base edges and joining edges, with hidden edges dashed."},"options":[{"value":"6","correct":false},{"value":"9","correct":true},{"value":"5","correct":false},{"value":"12","correct":false}]},{"id":2495,"scene":{"schemaVersion":1,"viewport":{"width":420,"height":255},"objects":[{"id":"stand","type":"polygon","points":[{"x":210,"y":90},{"x":185,"y":230},{"x":235,"y":230}]},{"id":"beam","type":"segment","x1":85,"y1":108,"x2":335,"y2":72},{"id":"base","type":"segment","x1":175,"y1":235,"x2":245,"y2":235},{"id":"left-string1","type":"segment","x1":85,"y1":108,"x2":10,"y2":198},{"id":"left-string2","type":"segment","x1":85,"y1":108,"x2":160,"y2":198},{"id":"left-pan","type":"segment","x1":5,"y1":198,"x2":165,"y2":198},{"id":"left-mass-0","type":"polygon","points":[{"x":51,"y":170},{"x":113,"y":170},{"x":113,"y":198},{"x":51,"y":198}]},{"id":"left-mass-label-0","type":"segment","x1":52,"y1":194,"x2":52.25,"y2":194,"label":"2.4 kg"},{"id":"right-string1","type":"segment","x1":335,"y1":72,"x2":260,"y2":162},{"id":"right-string2","type":"segment","x1":335,"y1":72,"x2":410,"y2":162},{"id":"right-pan","type":"segment","x1":255,"y1":162,"x2":415,"y2":162},{"id":"right-mass-0","type":"polygon","points":[{"x":267,"y":134},{"x":329,"y":134},{"x":329,"y":162},{"x":267,"y":162}]},{"id":"right-mass-label-0","type":"segment","x1":268,"y1":158,"x2":268.25,"y2":158,"label":"850 g"},{"id":"right-mass-1","type":"polygon","points":[{"x":335,"y":134},{"x":397,"y":134},{"x":397,"y":162},{"x":335,"y":162}]},{"id":"right-mass-label-1","type":"segment","x1":336,"y1":158,"x2":336.25,"y2":158,"label":"950 g"}],"altTextAr":"ميزان ذو كفتين؛ الكفة التي تحمل 2.4 كغ أخفض من الكفة التي تحمل ثقلين 850 غ و950 غ.","altTextEn":"Two-pan balance; the pan holding 2.4 kg is lower than the pan holding 850 g and 950 g."},"options":[{"value":"400","correct":false},{"value":"600","correct":true},{"value":"850","correct":false},{"value":"1800","correct":false}]},{"id":3036,"scene":{"schemaVersion":1,"viewport":{"width":420,"height":255},"objects":[{"id":"stand","type":"polygon","points":[{"x":210,"y":90},{"x":185,"y":230},{"x":235,"y":230}]},{"id":"beam","type":"segment","x1":85,"y1":90,"x2":335,"y2":90},{"id":"base","type":"segment","x1":175,"y1":235,"x2":245,"y2":235},{"id":"left-string1","type":"segment","x1":85,"y1":90,"x2":10,"y2":180},{"id":"left-string2","type":"segment","x1":85,"y1":90,"x2":160,"y2":180},{"id":"left-pan","type":"segment","x1":5,"y1":180,"x2":165,"y2":180},{"id":"left-mass-0","type":"polygon","points":[{"x":17,"y":152},{"x":79,"y":152},{"x":79,"y":180},{"x":17,"y":180}]},{"id":"left-mass-label-0","type":"segment","x1":18,"y1":176,"x2":18.25,"y2":176,"label":"x kg"},{"id":"left-mass-1","type":"polygon","points":[{"x":85,"y":152},{"x":147,"y":152},{"x":147,"y":180},{"x":85,"y":180}]},{"id":"left-mass-label-1","type":"segment","x1":86,"y1":176,"x2":86.25,"y2":176,"label":"4 kg"},{"id":"right-string1","type":"segment","x1":335,"y1":90,"x2":260,"y2":180},{"id":"right-string2","type":"segment","x1":335,"y1":90,"x2":410,"y2":180},{"id":"right-pan","type":"segment","x1":255,"y1":180,"x2":415,"y2":180},{"id":"right-mass-0","type":"polygon","points":[{"x":301,"y":152},{"x":363,"y":152},{"x":363,"y":180},{"x":301,"y":180}]},{"id":"right-mass-label-0","type":"segment","x1":302,"y1":176,"x2":302.25,"y2":176,"label":"13 kg"}],"altTextAr":"ميزان متعادل؛ على كفة صندوق كتلته x كغ وثقل 4 كغ، وعلى الأخرى ثقل 13 كغ.","altTextEn":"Level balance with a box of mass x kg and a 4 kg weight on one pan, and a 13 kg weight on the other."},"options":[{"value":"x-4=13","correct":false},{"value":"4x=13","correct":false},{"value":"x+4=13","correct":true},{"value":"x+13=4","correct":false}]},{"id":3065,"scene":{"schemaVersion":1,"viewport":{"width":540,"height":300},"objects":[{"id":"label-A","type":"segment","x1":15,"y1":60,"x2":15.25,"y2":60,"label":"A"},{"id":"ruler-A","type":"polygon","points":[{"x":55,"y":35},{"x":485,"y":35},{"x":485,"y":80},{"x":55,"y":80}]},{"id":"A-tick-0","type":"segment","x1":60,"y1":35,"x2":60,"y2":53},{"id":"A-tick-1","type":"segment","x1":130,"y1":35,"x2":130,"y2":53},{"id":"A-tick-2","type":"segment","x1":200,"y1":35,"x2":200,"y2":53},{"id":"A-tick-3","type":"segment","x1":270,"y1":35,"x2":270,"y2":53},{"id":"A-tick-4","type":"segment","x1":340,"y1":35,"x2":340,"y2":53},{"id":"A-tick-5","type":"segment","x1":410,"y1":35,"x2":410,"y2":53},{"id":"A-tick-6","type":"segment","x1":480,"y1":35,"x2":480,"y2":53},{"id":"A-number-0","type":"segment","x1":50,"y1":73,"x2":50.25,"y2":73,"label":"0"},{"id":"A-number-5","type":"segment","x1":120,"y1":73,"x2":120.25,"y2":73,"label":"5"},{"id":"A-number-10","type":"segment","x1":190,"y1":73,"x2":190.25,"y2":73,"label":"10"},{"id":"A-number-15","type":"segment","x1":260,"y1":73,"x2":260.25,"y2":73,"label":"15"},{"id":"A-number-20","type":"segment","x1":330,"y1":73,"x2":330.25,"y2":73,"label":"20"},{"id":"A-number-25","type":"segment","x1":400,"y1":73,"x2":400.25,"y2":73,"label":"25"},{"id":"A-number-30","type":"segment","x1":470,"y1":73,"x2":470.25,"y2":73,"label":"30"},{"id":"A-unit","type":"segment","x1":488,"y1":73,"x2":488.25,"y2":73,"label":"cm"},{"id":"label-B","type":"segment","x1":15,"y1":125,"x2":15.25,"y2":125,"label":"B"},{"id":"ruler-B","type":"polygon","points":[{"x":55,"y":100},{"x":177,"y":100},{"x":177,"y":145},{"x":55,"y":145}]},{"id":"B-tick-0","type":"segment","x1":60,"y1":100,"x2":60,"y2":118},{"id":"B-tick-1","type":"segment","x1":74,"y1":100,"x2":74,"y2":110},{"id":"B-tick-2","type":"segment","x1":88,"y1":100,"x2":88,"y2":110},{"id":"B-tick-3","type":"segment","x1":102,"y1":100,"x2":102,"y2":110},{"id":"B-tick-4","type":"segment","x1":116,"y1":100,"x2":116,"y2":110},{"id":"B-tick-5","type":"segment","x1":130,"y1":100,"x2":130,"y2":118},{"id":"B-tick-6","type":"segment","x1":144,"y1":100,"x2":144,"y2":110},{"id":"B-tick-7","type":"segment","x1":158,"y1":100,"x2":158,"y2":110},{"id":"B-tick-8","type":"segment","x1":172,"y1":100,"x2":172,"y2":110},{"id":"B-number-0","type":"segment","x1":50,"y1":138,"x2":50.25,"y2":138,"label":"0"},{"id":"B-number-5","type":"segment","x1":120,"y1":138,"x2":120.25,"y2":138,"label":"5"},{"id":"B-number-8","type":"segment","x1":162,"y1":138,"x2":162.25,"y2":138,"label":"8"},{"id":"B-unit","type":"segment","x1":180,"y1":138,"x2":180.25,"y2":138,"label":"cm"},{"id":"label-C","type":"segment","x1":15,"y1":190,"x2":15.25,"y2":190,"label":"C"},{"id":"ruler-C","type":"polygon","points":[{"x":55,"y":165},{"x":485,"y":165},{"x":485,"y":210},{"x":55,"y":210}]},{"id":"C-tick-0","type":"segment","x1":60,"y1":165,"x2":60,"y2":183},{"id":"C-tick-1","type":"segment","x1":74,"y1":165,"x2":74,"y2":175},{"id":"C-tick-2","type":"segment","x1":88,"y1":165,"x2":88,"y2":175},{"id":"C-tick-3","type":"segment","x1":102,"y1":165,"x2":102,"y2":175},{"id":"C-tick-4","type":"segment","x1":116,"y1":165,"x2":116,"y2":175},{"id":"C-tick-5","type":"segment","x1":130,"y1":165,"x2":130,"y2":183},{"id":"C-tick-6","type":"segment","x1":144,"y1":165,"x2":144,"y2":175},{"id":"C-tick-7","type":"segment","x1":158,"y1":165,"x2":158,"y2":175},{"id":"C-tick-8","type":"segment","x1":172,"y1":165,"x2":172,"y2":175},{"id":"C-tick-9","type":"segment","x1":186,"y1":165,"x2":186,"y2":175},{"id":"C-tick-10","type":"segment","x1":200,"y1":165,"x2":200,"y2":183},{"id":"C-tick-11","type":"segment","x1":214,"y1":165,"x2":214,"y2":175},{"id":"C-tick-12","type":"segment","x1":228,"y1":165,"x2":228,"y2":175},{"id":"C-tick-13","type":"segment","x1":242,"y1":165,"x2":242,"y2":175},{"id":"C-tick-14","type":"segment","x1":256,"y1":165,"x2":256,"y2":175},{"id":"C-tick-15","type":"segment","x1":270,"y1":165,"x2":270,"y2":183},{"id":"C-tick-16","type":"segment","x1":284,"y1":165,"x2":284,"y2":175},{"id":"C-tick-17","type":"segment","x1":298,"y1":165,"x2":298,"y2":175},{"id":"C-tick-18","type":"segment","x1":312,"y1":165,"x2":312,"y2":175},{"id":"C-tick-19","type":"segment","x1":326,"y1":165,"x2":326,"y2":175},{"id":"C-tick-20","type":"segment","x1":340,"y1":165,"x2":340,"y2":183},{"id":"C-tick-21","type":"segment","x1":354,"y1":165,"x2":354,"y2":175},{"id":"C-tick-22","type":"segment","x1":368,"y1":165,"x2":368,"y2":175},{"id":"C-tick-23","type":"segment","x1":382,"y1":165,"x2":382,"y2":175},{"id":"C-tick-24","type":"segment","x1":396,"y1":165,"x2":396,"y2":175},{"id":"C-tick-25","type":"segment","x1":410,"y1":165,"x2":410,"y2":183},{"id":"C-tick-26","type":"segment","x1":424,"y1":165,"x2":424,"y2":175},{"id":"C-tick-27","type":"segment","x1":438,"y1":165,"x2":438,"y2":175},{"id":"C-tick-28","type":"segment","x1":452,"y1":165,"x2":452,"y2":175},{"id":"C-tick-29","type":"segment","x1":466,"y1":165,"x2":466,"y2":175},{"id":"C-tick-30","type":"segment","x1":480,"y1":165,"x2":480,"y2":183},{"id":"C-number-0","type":"segment","x1":50,"y1":203,"x2":50.25,"y2":203,"label":"0"},{"id":"C-number-5","type":"segment","x1":120,"y1":203,"x2":120.25,"y2":203,"label":"5"},{"id":"C-number-10","type":"segment","x1":190,"y1":203,"x2":190.25,"y2":203,"label":"10"},{"id":"C-number-15","type":"segment","x1":260,"y1":203,"x2":260.25,"y2":203,"label":"15"},{"id":"C-number-20","type":"segment","x1":330,"y1":203,"x2":330.25,"y2":203,"label":"20"},{"id":"C-number-25","type":"segment","x1":400,"y1":203,"x2":400.25,"y2":203,"label":"25"},{"id":"C-number-30","type":"segment","x1":470,"y1":203,"x2":470.25,"y2":203,"label":"30"},{"id":"C-unit","type":"segment","x1":488,"y1":203,"x2":488.25,"y2":203,"label":"cm"},{"id":"label-D","type":"segment","x1":15,"y1":255,"x2":15.25,"y2":255,"label":"D"},{"id":"ruler-D","type":"polygon","points":[{"x":55,"y":230},{"x":205,"y":230},{"x":205,"y":275},{"x":55,"y":275}]},{"id":"D-tick-0","type":"segment","x1":60,"y1":230,"x2":60,"y2":248},{"id":"D-tick-1","type":"segment","x1":200,"y1":230,"x2":200,"y2":248},{"id":"D-number-0","type":"segment","x1":50,"y1":268,"x2":50.25,"y2":268,"label":"0"},{"id":"D-number-10","type":"segment","x1":190,"y1":268,"x2":190.25,"y2":268,"label":"10"},{"id":"D-unit","type":"segment","x1":208,"y1":268,"x2":208.25,"y2":268,"label":"cm"}],"altTextAr":"أربع مساطر مرسومة بالمقياس نفسه: A طولها 30 سم وعلاماتها كل 5 سم؛ B طولها 8 سم وعلاماتها كل سم؛ C طولها 30 سم وعلاماتها كل سم؛ D طولها 10 سم وعلاماتها عند الطرفين فقط.","altTextEn":"Four rulers at the same scale: A 30 cm marked every 5 cm; B 8 cm marked every centimetre; C 30 cm marked every centimetre; D 10 cm with endpoint marks only."},"options":[{"value":"A","correct":false},{"value":"B","correct":false},{"value":"C","correct":true},{"value":"D","correct":false}]},{"id":3086,"scene":{"schemaVersion":1,"viewport":{"width":360,"height":190},"objects":[{"id":"curved-line","type":"angle","cx":180,"cy":150,"radius":115,"startDegrees":20,"endDegrees":160}],"altTextAr":"خط منحنٍ مفتوح، دون رسم أي طريقة قياس أو طول معلوم.","altTextEn":"An open curved line, with no measurement method or length shown."},"options":[{"value":"A","correct":false},{"value":"B","correct":true},{"value":"C","correct":false},{"value":"D","correct":false}]},{"id":424,"scene":{"schemaVersion":1,"viewport":{"width":360,"height":250},"objects":[{"id":"remaining-ray-0","type":"segment","x1":180,"y1":125,"x2":112.824855787278,"y2":57.82485578727798},{"id":"remaining-ray-1","type":"segment","x1":180,"y1":125,"x2":85,"y2":124.99999999999999},{"id":"remaining-ray-2","type":"segment","x1":180,"y1":125,"x2":112.82485578727797,"y2":192.175144212722},{"id":"remaining-ray-3","type":"segment","x1":180,"y1":125,"x2":179.99999999999997,"y2":220},{"id":"remaining-ray-4","type":"segment","x1":180,"y1":125,"x2":247.175144212722,"y2":192.17514421272205},{"id":"remaining-ray-5","type":"segment","x1":180,"y1":125,"x2":275,"y2":125.00000000000003},{"id":"remaining-arc","type":"angle","cx":180,"cy":125,"radius":95,"startDegrees":135,"endDegrees":360},{"id":"missing-arc-0","type":"angle","cx":180,"cy":125,"radius":95,"startDegrees":0,"endDegrees":6},{"id":"missing-arc-1","type":"angle","cx":180,"cy":125,"radius":95,"startDegrees":11.25,"endDegrees":17.25},{"id":"missing-arc-2","type":"angle","cx":180,"cy":125,"radius":95,"startDegrees":22.5,"endDegrees":28.5},{"id":"missing-arc-3","type":"angle","cx":180,"cy":125,"radius":95,"startDegrees":33.75,"endDegrees":39.75},{"id":"missing-arc-4","type":"angle","cx":180,"cy":125,"radius":95,"startDegrees":45,"endDegrees":51},{"id":"missing-arc-5","type":"angle","cx":180,"cy":125,"radius":95,"startDegrees":56.25,"endDegrees":62.25},{"id":"missing-arc-6","type":"angle","cx":180,"cy":125,"radius":95,"startDegrees":67.5,"endDegrees":73.5},{"id":"missing-arc-7","type":"angle","cx":180,"cy":125,"radius":95,"startDegrees":78.75,"endDegrees":84.75},{"id":"missing-arc-8","type":"angle","cx":180,"cy":125,"radius":95,"startDegrees":90,"endDegrees":96},{"id":"missing-arc-9","type":"angle","cx":180,"cy":125,"radius":95,"startDegrees":101.25,"endDegrees":107.25},{"id":"missing-arc-10","type":"angle","cx":180,"cy":125,"radius":95,"startDegrees":112.5,"endDegrees":118.5},{"id":"missing-arc-11","type":"angle","cx":180,"cy":125,"radius":95,"startDegrees":123.75,"endDegrees":129.75},{"id":"missing-ray-45-0","type":"segment","x1":188.48528137423858,"y1":116.51471862576143,"x2":194.14213562373095,"y2":110.85786437626905},{"id":"missing-ray-45-1","type":"segment","x1":199.79898987322332,"y1":105.20101012677668,"x2":205.45584412271572,"y2":99.54415587728428},{"id":"missing-ray-45-2","type":"segment","x1":211.1126983722081,"y1":93.88730162779191,"x2":216.76955262170048,"y2":88.23044737829953},{"id":"missing-ray-45-3","type":"segment","x1":222.42640687119285,"y1":82.57359312880715,"x2":228.08326112068522,"y2":76.91673887931478},{"id":"missing-ray-45-4","type":"segment","x1":233.74011537017762,"y1":71.2598846298224,"x2":239.39696961967,"y2":65.60303038033001},{"id":"missing-ray-90-0","type":"segment","x1":180,"y1":113,"x2":180,"y2":105},{"id":"missing-ray-90-1","type":"segment","x1":180,"y1":97,"x2":180,"y2":89},{"id":"missing-ray-90-2","type":"segment","x1":180,"y1":81,"x2":180,"y2":73},{"id":"missing-ray-90-3","type":"segment","x1":180,"y1":65,"x2":180,"y2":57},{"id":"missing-ray-90-4","type":"segment","x1":180,"y1":49,"x2":180,"y2":41}],"altTextAr":"فطيرة مقسمة إلى ثمانية أجزاء متساوية؛ خمسة أجزاء متبقية بخط متصل، وثلاثة أجزاء مأكولة محددة بخطوط متقطعة.","altTextEn":"Pie divided into eight equal sectors; five remaining sectors have solid outlines and three eaten sectors have dashed outlines."},"options":[{"value":"\\frac{3}{8}","correct":true},{"value":"\\frac{5}{8}","correct":false},{"value":"\\frac{3}{5}","correct":false},{"value":"\\frac{8}{3}","correct":false}]},{"id":1920,"scene":{"schemaVersion":1,"viewport":{"width":390,"height":280},"objects":[{"id":"cell-0-0","type":"polygon","points":[{"x":40,"y":25},{"x":78,"y":25},{"x":78,"y":63},{"x":40,"y":63}]},{"id":"hatch-0-0","type":"segment","x1":47,"y1":56,"x2":71,"y2":32},{"id":"cell-1-0","type":"polygon","points":[{"x":78,"y":25},{"x":116,"y":25},{"x":116,"y":63},{"x":78,"y":63}]},{"id":"hatch-1-0","type":"segment","x1":85,"y1":56,"x2":109,"y2":32},{"id":"cell-2-0","type":"polygon","points":[{"x":116,"y":25},{"x":154,"y":25},{"x":154,"y":63},{"x":116,"y":63}]},{"id":"hatch-2-0","type":"segment","x1":123,"y1":56,"x2":147,"y2":32},{"id":"cell-3-0","type":"polygon","points":[{"x":154,"y":25},{"x":192,"y":25},{"x":192,"y":63},{"x":154,"y":63}]},{"id":"hatch-3-0","type":"segment","x1":161,"y1":56,"x2":185,"y2":32},{"id":"cell-4-0","type":"polygon","points":[{"x":192,"y":25},{"x":230,"y":25},{"x":230,"y":63},{"x":192,"y":63}]},{"id":"hatch-4-0","type":"segment","x1":199,"y1":56,"x2":223,"y2":32},{"id":"cell-5-0","type":"polygon","points":[{"x":230,"y":25},{"x":268,"y":25},{"x":268,"y":63},{"x":230,"y":63}]},{"id":"hatch-5-0","type":"segment","x1":237,"y1":56,"x2":261,"y2":32},{"id":"cell-6-0","type":"polygon","points":[{"x":268,"y":25},{"x":306,"y":25},{"x":306,"y":63},{"x":268,"y":63}]},{"id":"hatch-6-0","type":"segment","x1":275,"y1":56,"x2":299,"y2":32},{"id":"cell-7-0","type":"polygon","points":[{"x":306,"y":25},{"x":344,"y":25},{"x":344,"y":63},{"x":306,"y":63}]},{"id":"hatch-7-0","type":"segment","x1":313,"y1":56,"x2":337,"y2":32},{"id":"cell-0-1","type":"polygon","points":[{"x":40,"y":63},{"x":78,"y":63},{"x":78,"y":101},{"x":40,"y":101}]},{"id":"hatch-0-1","type":"segment","x1":47,"y1":94,"x2":71,"y2":70},{"id":"cell-1-1","type":"polygon","points":[{"x":78,"y":63},{"x":116,"y":63},{"x":116,"y":101},{"x":78,"y":101}]},{"id":"cell-2-1","type":"polygon","points":[{"x":116,"y":63},{"x":154,"y":63},{"x":154,"y":101},{"x":116,"y":101}]},{"id":"cell-3-1","type":"polygon","points":[{"x":154,"y":63},{"x":192,"y":63},{"x":192,"y":101},{"x":154,"y":101}]},{"id":"cell-4-1","type":"polygon","points":[{"x":192,"y":63},{"x":230,"y":63},{"x":230,"y":101},{"x":192,"y":101}]},{"id":"cell-5-1","type":"polygon","points":[{"x":230,"y":63},{"x":268,"y":63},{"x":268,"y":101},{"x":230,"y":101}]},{"id":"cell-6-1","type":"polygon","points":[{"x":268,"y":63},{"x":306,"y":63},{"x":306,"y":101},{"x":268,"y":101}]},{"id":"cell-7-1","type":"polygon","points":[{"x":306,"y":63},{"x":344,"y":63},{"x":344,"y":101},{"x":306,"y":101}]},{"id":"hatch-7-1","type":"segment","x1":313,"y1":94,"x2":337,"y2":70},{"id":"cell-0-2","type":"polygon","points":[{"x":40,"y":101},{"x":78,"y":101},{"x":78,"y":139},{"x":40,"y":139}]},{"id":"hatch-0-2","type":"segment","x1":47,"y1":132,"x2":71,"y2":108},{"id":"cell-1-2","type":"polygon","points":[{"x":78,"y":101},{"x":116,"y":101},{"x":116,"y":139},{"x":78,"y":139}]},{"id":"cell-2-2","type":"polygon","points":[{"x":116,"y":101},{"x":154,"y":101},{"x":154,"y":139},{"x":116,"y":139}]},{"id":"cell-3-2","type":"polygon","points":[{"x":154,"y":101},{"x":192,"y":101},{"x":192,"y":139},{"x":154,"y":139}]},{"id":"cell-4-2","type":"polygon","points":[{"x":192,"y":101},{"x":230,"y":101},{"x":230,"y":139},{"x":192,"y":139}]},{"id":"cell-5-2","type":"polygon","points":[{"x":230,"y":101},{"x":268,"y":101},{"x":268,"y":139},{"x":230,"y":139}]},{"id":"cell-6-2","type":"polygon","points":[{"x":268,"y":101},{"x":306,"y":101},{"x":306,"y":139},{"x":268,"y":139}]},{"id":"cell-7-2","type":"polygon","points":[{"x":306,"y":101},{"x":344,"y":101},{"x":344,"y":139},{"x":306,"y":139}]},{"id":"hatch-7-2","type":"segment","x1":313,"y1":132,"x2":337,"y2":108},{"id":"cell-0-3","type":"polygon","points":[{"x":40,"y":139},{"x":78,"y":139},{"x":78,"y":177},{"x":40,"y":177}]},{"id":"hatch-0-3","type":"segment","x1":47,"y1":170,"x2":71,"y2":146},{"id":"cell-1-3","type":"polygon","points":[{"x":78,"y":139},{"x":116,"y":139},{"x":116,"y":177},{"x":78,"y":177}]},{"id":"cell-2-3","type":"polygon","points":[{"x":116,"y":139},{"x":154,"y":139},{"x":154,"y":177},{"x":116,"y":177}]},{"id":"cell-3-3","type":"polygon","points":[{"x":154,"y":139},{"x":192,"y":139},{"x":192,"y":177},{"x":154,"y":177}]},{"id":"cell-4-3","type":"polygon","points":[{"x":192,"y":139},{"x":230,"y":139},{"x":230,"y":177},{"x":192,"y":177}]},{"id":"cell-5-3","type":"polygon","points":[{"x":230,"y":139},{"x":268,"y":139},{"x":268,"y":177},{"x":230,"y":177}]},{"id":"cell-6-3","type":"polygon","points":[{"x":268,"y":139},{"x":306,"y":139},{"x":306,"y":177},{"x":268,"y":177}]},{"id":"cell-7-3","type":"polygon","points":[{"x":306,"y":139},{"x":344,"y":139},{"x":344,"y":177},{"x":306,"y":177}]},{"id":"hatch-7-3","type":"segment","x1":313,"y1":170,"x2":337,"y2":146},{"id":"cell-0-4","type":"polygon","points":[{"x":40,"y":177},{"x":78,"y":177},{"x":78,"y":215},{"x":40,"y":215}]},{"id":"hatch-0-4","type":"segment","x1":47,"y1":208,"x2":71,"y2":184},{"id":"cell-1-4","type":"polygon","points":[{"x":78,"y":177},{"x":116,"y":177},{"x":116,"y":215},{"x":78,"y":215}]},{"id":"cell-2-4","type":"polygon","points":[{"x":116,"y":177},{"x":154,"y":177},{"x":154,"y":215},{"x":116,"y":215}]},{"id":"cell-3-4","type":"polygon","points":[{"x":154,"y":177},{"x":192,"y":177},{"x":192,"y":215},{"x":154,"y":215}]},{"id":"cell-4-4","type":"polygon","points":[{"x":192,"y":177},{"x":230,"y":177},{"x":230,"y":215},{"x":192,"y":215}]},{"id":"cell-5-4","type":"polygon","points":[{"x":230,"y":177},{"x":268,"y":177},{"x":268,"y":215},{"x":230,"y":215}]},{"id":"cell-6-4","type":"polygon","points":[{"x":268,"y":177},{"x":306,"y":177},{"x":306,"y":215},{"x":268,"y":215}]},{"id":"cell-7-4","type":"polygon","points":[{"x":306,"y":177},{"x":344,"y":177},{"x":344,"y":215},{"x":306,"y":215}]},{"id":"hatch-7-4","type":"segment","x1":313,"y1":208,"x2":337,"y2":184},{"id":"cell-0-5","type":"polygon","points":[{"x":40,"y":215},{"x":78,"y":215},{"x":78,"y":253},{"x":40,"y":253}]},{"id":"hatch-0-5","type":"segment","x1":47,"y1":246,"x2":71,"y2":222},{"id":"cell-1-5","type":"polygon","points":[{"x":78,"y":215},{"x":116,"y":215},{"x":116,"y":253},{"x":78,"y":253}]},{"id":"hatch-1-5","type":"segment","x1":85,"y1":246,"x2":109,"y2":222},{"id":"cell-2-5","type":"polygon","points":[{"x":116,"y":215},{"x":154,"y":215},{"x":154,"y":253},{"x":116,"y":253}]},{"id":"hatch-2-5","type":"segment","x1":123,"y1":246,"x2":147,"y2":222},{"id":"cell-3-5","type":"polygon","points":[{"x":154,"y":215},{"x":192,"y":215},{"x":192,"y":253},{"x":154,"y":253}]},{"id":"hatch-3-5","type":"segment","x1":161,"y1":246,"x2":185,"y2":222},{"id":"cell-4-5","type":"polygon","points":[{"x":192,"y":215},{"x":230,"y":215},{"x":230,"y":253},{"x":192,"y":253}]},{"id":"hatch-4-5","type":"segment","x1":199,"y1":246,"x2":223,"y2":222},{"id":"cell-5-5","type":"polygon","points":[{"x":230,"y":215},{"x":268,"y":215},{"x":268,"y":253},{"x":230,"y":253}]},{"id":"hatch-5-5","type":"segment","x1":237,"y1":246,"x2":261,"y2":222},{"id":"cell-6-5","type":"polygon","points":[{"x":268,"y":215},{"x":306,"y":215},{"x":306,"y":253},{"x":268,"y":253}]},{"id":"hatch-6-5","type":"segment","x1":275,"y1":246,"x2":299,"y2":222},{"id":"cell-7-5","type":"polygon","points":[{"x":306,"y":215},{"x":344,"y":215},{"x":344,"y":253},{"x":306,"y":253}]},{"id":"hatch-7-5","type":"segment","x1":313,"y1":246,"x2":337,"y2":222}],"altTextAr":"أرضية من ثمانية أعمدة وستة صفوف من البلاطات المربعة؛ البلاطات المطلية على الحواف الأربع مميزة بخط مائل داخل كل بلاطة.","altTextEn":"Floor of eight columns and six rows of square tiles; painted boundary tiles are marked by a diagonal stroke inside each tile."},"options":[{"value":"28","correct":false},{"value":"20","correct":false},{"value":"24","correct":true},{"value":"48","correct":false}]},{"id":2936,"scene":{"schemaVersion":1,"viewport":{"width":360,"height":270},"objects":[{"id":"stack","type":"polygon","points":[{"x":150,"y":35},{"x":240,"y":35},{"x":240,"y":235},{"x":150,"y":235}]},{"id":"boundary-18","type":"segment","x1":150,"y1":145,"x2":240,"y2":145},{"id":"boundary-30","type":"segment","x1":150,"y1":85,"x2":240,"y2":85},{"id":"axis","type":"segment","x1":110,"y1":235,"x2":110,"y2":35},{"id":"tick-0","type":"segment","x1":105,"y1":235,"x2":150,"y2":235},{"id":"label-0","type":"segment","x1":75,"y1":243,"x2":75.25,"y2":243,"label":"0"},{"id":"tick-18","type":"segment","x1":105,"y1":145,"x2":150,"y2":145},{"id":"label-18","type":"segment","x1":75,"y1":153,"x2":75.25,"y2":153,"label":"18"},{"id":"tick-30","type":"segment","x1":105,"y1":85,"x2":150,"y2":85},{"id":"label-30","type":"segment","x1":75,"y1":93,"x2":75.25,"y2":93,"label":"30"},{"id":"tick-40","type":"segment","x1":105,"y1":35,"x2":150,"y2":35},{"id":"label-40","type":"segment","x1":75,"y1":43,"x2":75.25,"y2":43,"label":"40"}],"altTextAr":"عمود تراكمي من الصفر، وحدوده عند 18 و30 و40؛ الأجزاء الثلاثة مفصولة بخطوط أفقية.","altTextEn":"Stacked bar beginning at zero, with boundaries at 18, 30 and 40; three segments separated by horizontal lines."},"options":[{"value":"30","correct":false},{"value":"18","correct":false},{"value":"12","correct":true},{"value":"10","correct":false}]},{"id":3035,"scene":{"schemaVersion":1,"viewport":{"width":420,"height":330},"objects":[{"id":"cube-0","type":"segment","x1":40,"y1":75,"x2":110,"y2":75},{"id":"cube-1","type":"segment","x1":110,"y1":75,"x2":110,"y2":145},{"id":"cube-2","type":"segment","x1":110,"y1":145,"x2":40,"y2":145},{"id":"cube-3","type":"segment","x1":40,"y1":145,"x2":40,"y2":75},{"id":"cube-4","type":"segment","x1":65,"y1":55,"x2":135,"y2":55},{"id":"cube-5","type":"segment","x1":135,"y1":55,"x2":135,"y2":125},{"id":"cube-6","type":"segment","x1":40,"y1":75,"x2":65,"y2":55},{"id":"cube-7","type":"segment","x1":110,"y1":75,"x2":135,"y2":55},{"id":"cube-8","type":"segment","x1":110,"y1":145,"x2":135,"y2":125},{"id":"prism-0","type":"segment","x1":245,"y1":145,"x2":280,"y2":75},{"id":"prism-1","type":"segment","x1":280,"y1":75,"x2":315,"y2":145},{"id":"prism-2","type":"segment","x1":315,"y1":145,"x2":245,"y2":145},{"id":"prism-3","type":"segment","x1":280,"y1":75,"x2":310,"y2":45},{"id":"prism-4","type":"segment","x1":310,"y1":45,"x2":345,"y2":115},{"id":"prism-5","type":"segment","x1":345,"y1":115,"x2":315,"y2":145},{"id":"prism-6","type":"segment","x1":245,"y1":145,"x2":275,"y2":115},{"id":"cylinder-top","type":"polygon","points":[{"x":123,"y":225},{"x":121.70518139898459,"y":228.36464758633278},{"x":117.90896534380867,"y":231.5},{"x":111.87005768508881,"y":234.1923881554251},{"x":104,"y":236.2583302491977},{"x":94.83512371389578,"y":237.5570357417579},{"x":85,"y":238},{"x":75.16487628610422,"y":237.5570357417579},{"x":66,"y":236.2583302491977},{"x":58.1299423149112,"y":234.1923881554251},{"x":52.091034656191326,"y":231.5},{"x":48.29481860101541,"y":228.36464758633278},{"x":47,"y":225},{"x":48.29481860101541,"y":221.63535241366722},{"x":52.091034656191326,"y":218.5},{"x":58.129942314911176,"y":215.8076118445749},{"x":65.99999999999999,"y":213.74166975080232},{"x":75.16487628610422,"y":212.4429642582421},{"x":85,"y":212},{"x":94.83512371389577,"y":212.4429642582421},{"x":104,"y":213.7416697508023},{"x":111.8700576850888,"y":215.8076118445749},{"x":117.90896534380866,"y":218.5},{"x":121.70518139898459,"y":221.63535241366722}]},{"id":"cylinder-bottom-0","type":"segment","x1":123,"y1":300,"x2":121.70518139898459,"y2":303.36464758633275},{"id":"cylinder-bottom-1","type":"segment","x1":121.70518139898459,"y1":303.36464758633275,"x2":117.90896534380867,"y2":306.5},{"id":"cylinder-bottom-2","type":"segment","x1":117.90896534380867,"y1":306.5,"x2":111.87005768508881,"y2":309.19238815542514},{"id":"cylinder-bottom-3","type":"segment","x1":111.87005768508881,"y1":309.19238815542514,"x2":104,"y2":311.2583302491977},{"id":"cylinder-bottom-4","type":"segment","x1":104,"y1":311.2583302491977,"x2":94.83512371389578,"y2":312.5570357417579},{"id":"cylinder-bottom-5","type":"segment","x1":94.83512371389578,"y1":312.5570357417579,"x2":85,"y2":313},{"id":"cylinder-bottom-6","type":"segment","x1":85,"y1":313,"x2":75.16487628610422,"y2":312.5570357417579},{"id":"cylinder-bottom-7","type":"segment","x1":75.16487628610422,"y1":312.5570357417579,"x2":66,"y2":311.2583302491977},{"id":"cylinder-bottom-8","type":"segment","x1":66,"y1":311.2583302491977,"x2":58.1299423149112,"y2":309.19238815542514},{"id":"cylinder-bottom-9","type":"segment","x1":58.1299423149112,"y1":309.19238815542514,"x2":52.091034656191326,"y2":306.5},{"id":"cylinder-bottom-10","type":"segment","x1":52.091034656191326,"y1":306.5,"x2":48.29481860101541,"y2":303.36464758633275},{"id":"cylinder-bottom-11","type":"segment","x1":48.29481860101541,"y1":303.36464758633275,"x2":47,"y2":300},{"id":"cylinder-left","type":"segment","x1":47,"y1":225,"x2":47,"y2":300},{"id":"cylinder-right","type":"segment","x1":123,"y1":225,"x2":123,"y2":300},{"id":"pyramid-0","type":"segment","x1":240,"y1":300,"x2":315,"y2":300},{"id":"pyramid-1","type":"segment","x1":315,"y1":300,"x2":345,"y2":270},{"id":"pyramid-2","type":"segment","x1":345,"y1":270,"x2":290,"y2":205},{"id":"pyramid-3","type":"segment","x1":290,"y1":205,"x2":240,"y2":300},{"id":"pyramid-4","type":"segment","x1":290,"y1":205,"x2":315,"y2":300},{"id":"A","type":"segment","x1":35,"y1":42,"x2":35.25,"y2":42,"label":"A"},{"id":"B","type":"segment","x1":235,"y1":36,"x2":235.25,"y2":36,"label":"B"},{"id":"C","type":"segment","x1":35,"y1":205,"x2":35.25,"y2":205,"label":"C"},{"id":"D","type":"segment","x1":235,"y1":205,"x2":235.25,"y2":205,"label":"D"}],"altTextAr":"أربعة مجسمات مرسومة: A مكعب، B منشور ثلاثي، C أسطوانة، D هرم ذو قاعدة مربعة.","altTextEn":"Four solids: A cube, B triangular prism, C cylinder, D square-based pyramid."},"options":[{"value":"A","correct":false},{"value":"B","correct":true},{"value":"C","correct":false},{"value":"D","correct":false}]},{"id":701,"scene":{"schemaVersion":1,"viewport":{"width":360,"height":230},"objects":[{"id":"horizontal","type":"segment","x1":30,"y1":115,"x2":330,"y2":115},{"id":"oblique","type":"segment","x1":115.72123903134606,"y1":191.6044443118978,"x2":244.27876096865396,"y2":38.39555568810219},{"id":"given","type":"segment","x1":221,"y1":98,"x2":221.25,"y2":98,"label":"(x+20)°"},{"id":"opposite","type":"segment","x1":66,"y1":150,"x2":66.25,"y2":150,"label":"(3x−40)°"}],"altTextAr":"مستقيمان متقاطعان، زاويتان متقابلتان معلّمتان بالتعبيرين x+20 و3x−40 بالدرجات.","altTextEn":"Two intersecting lines; opposite angles labeled x+20 and 3x−40 degrees."},"options":[{"value":"20","correct":false},{"value":"30","correct":true},{"value":"40","correct":false},{"value":"60","correct":false}]},{"id":702,"scene":{"schemaVersion":1,"viewport":{"width":360,"height":230},"objects":[{"id":"horizontal","type":"segment","x1":30,"y1":115,"x2":330,"y2":115},{"id":"oblique","type":"segment","x1":137.73817382593006,"y1":205.630778703665,"x2":222.26182617406994,"y2":24.369221296335013},{"id":"given","type":"segment","x1":221,"y1":98,"x2":221.25,"y2":98,"label":"(2x+5)°"},{"id":"opposite","type":"segment","x1":66,"y1":150,"x2":66.25,"y2":150,"label":"(x+35)°"}],"altTextAr":"مستقيمان متقاطعان، زاويتان متقابلتان معلّمتان بالتعبيرين 2x+5 وx+35 بالدرجات.","altTextEn":"Two intersecting lines; opposite angles labeled 2x+5 and x+35 degrees."},"options":[{"value":"30","correct":false},{"value":"35","correct":false},{"value":"60","correct":false},{"value":"65","correct":true}]},{"id":703,"scene":{"schemaVersion":1,"viewport":{"width":360,"height":230},"objects":[{"id":"horizontal","type":"segment","x1":30,"y1":115,"x2":330,"y2":115},{"id":"oblique","type":"segment","x1":150.76282952772632,"y1":210.63047559630354,"x2":209.23717047227368,"y2":19.36952440369646},{"id":"given","type":"segment","x1":221,"y1":98,"x2":221.25,"y2":98,"label":"?"},{"id":"opposite","type":"segment","x1":66,"y1":150,"x2":66.25,"y2":150,"label":"?"}],"altTextAr":"مستقيمان متقاطعان، علامتا استفهام في الزاويتين المتقابلتين بالرأس؛ مجموع قياسيهما معطى في السؤال.","altTextEn":"Two intersecting lines with question marks in the vertically opposite angles; their sum is given in the question."},"options":[{"value":"63","correct":false},{"value":"70","correct":false},{"value":"73","correct":true},{"value":"146","correct":false}]},{"id":704,"scene":{"schemaVersion":1,"viewport":{"width":360,"height":230},"objects":[{"id":"horizontal","type":"segment","x1":30,"y1":115,"x2":330,"y2":115},{"id":"oblique","type":"segment","x1":137.73817382593006,"y1":205.630778703665,"x2":222.26182617406994,"y2":24.369221296335013},{"id":"given","type":"segment","x1":221,"y1":98,"x2":221.25,"y2":98,"label":"65°"}],"altTextAr":"مستقيمان متقاطعان، زاوية واحدة معلّمة بـ65°، وبقية الزوايا دون قياسات.","altTextEn":"Two intersecting lines, one angle labeled 65°, the other angles unlabeled."},"options":[{"value":"1","correct":false},{"value":"2","correct":true},{"value":"3","correct":false},{"value":"4","correct":false}]},{"id":768,"scene":{"schemaVersion":1,"viewport":{"width":360,"height":260},"objects":[{"id":"edge-0","type":"segment","x1":75,"y1":85,"x2":205,"y2":85},{"id":"edge-1","type":"segment","x1":205,"y1":85,"x2":205,"y2":215},{"id":"edge-2","type":"segment","x1":205,"y1":215,"x2":75,"y2":215},{"id":"edge-3","type":"segment","x1":75,"y1":215,"x2":75,"y2":85},{"id":"edge-4","type":"segment","x1":125,"y1":40,"x2":255,"y2":40},{"id":"edge-5","type":"segment","x1":255,"y1":40,"x2":255,"y2":170},{"id":"edge-6","type":"segment","x1":75,"y1":85,"x2":125,"y2":40},{"id":"edge-7","type":"segment","x1":205,"y1":85,"x2":255,"y2":40},{"id":"edge-8","type":"segment","x1":205,"y1":215,"x2":255,"y2":170},{"id":"length","type":"segment","x1":111,"y1":237,"x2":111.25,"y2":237,"label":"3 cm"}],"altTextAr":"مكعب مرسوم بمنظور، طول حرفه الأمامي السفلي 3 سم.","altTextEn":"Cube in perspective; the front lower edge is labeled 3 cm."},"options":[{"value":"9","correct":false},{"value":"18","correct":false},{"value":"27","correct":true},{"value":"81","correct":false}]},{"id":832,"scene":{"schemaVersion":1,"viewport":{"width":360,"height":220},"objects":[{"id":"edge-0","type":"segment","x1":180,"y1":32,"x2":254.18240827102198,"y2":85.8966744387541},{"id":"edge-1","type":"segment","x1":254.18240827102198,"y1":85.8966744387541,"x2":225.84724967881291,"y2":173.1033255612459},{"id":"edge-2","type":"segment","x1":225.84724967881291,"y1":173.1033255612459,"x2":134.1527503211871,"y2":173.10332556124592},{"id":"edge-3","type":"segment","x1":134.1527503211871,"y1":173.10332556124592,"x2":105.81759172897802,"y2":85.89667443875412},{"id":"edge-4","type":"segment","x1":105.81759172897802,"y1":85.89667443875412,"x2":180,"y2":32},{"id":"vertex-0","type":"circle","cx":180,"cy":32,"r":5},{"id":"vertex-1","type":"circle","cx":254.18240827102198,"cy":85.8966744387541,"r":5},{"id":"vertex-2","type":"circle","cx":225.84724967881291,"cy":173.1033255612459,"r":5},{"id":"vertex-3","type":"circle","cx":134.1527503211871,"cy":173.10332556124592,"r":5},{"id":"vertex-4","type":"circle","cx":105.81759172897802,"cy":85.89667443875412,"r":5}],"altTextAr":"خمسة رؤوس غير ملوّنة متصلة بحواف تشكّل دورة مغلقة واحدة.","altTextEn":"Five uncolored vertices connected by edges forming one closed cycle."},"options":[{"value":"2","correct":false},{"value":"4","correct":false},{"value":"5","correct":false},{"value":"3","correct":true}]},{"id":1698,"scene":{"schemaVersion":1,"viewport":{"width":360,"height":260},"objects":[{"id":"parallelogram","type":"polygon","points":[{"x":95,"y":215},{"x":185,"y":170},{"x":230,"y":35},{"x":140,"y":80}]},{"id":"u","type":"vector","x1":95,"y1":215,"x2":185,"y2":170},{"id":"v","type":"vector","x1":95,"y1":215,"x2":140,"y2":80},{"id":"u-label","type":"segment","x1":162,"y1":219,"x2":162.25,"y2":219,"label":"(2, 1)"},{"id":"v-label","type":"segment","x1":49,"y1":132,"x2":49.25,"y2":132,"label":"(1, 3)"}],"altTextAr":"متوازي أضلاع ضلعاه المتجاوران متجهان من نقطة مشتركة، مركبات الأول (2، 1) والثاني (1، 3).","altTextEn":"Parallelogram with adjacent vectors from a common point, components (2,1) and (1,3)."},"options":[{"value":"3","correct":false},{"value":"4","correct":false},{"value":"5","correct":true},{"value":"7","correct":false}]},{"id":1728,"scene":{"schemaVersion":1,"viewport":{"width":400,"height":180},"objects":[{"id":"short-0","type":"polygon","points":[{"x":40,"y":35},{"x":80,"y":35},{"x":80,"y":71},{"x":40,"y":71}]},{"id":"short-1","type":"polygon","points":[{"x":80,"y":35},{"x":120,"y":35},{"x":120,"y":71},{"x":80,"y":71}]},{"id":"short-2","type":"polygon","points":[{"x":120,"y":35},{"x":160,"y":35},{"x":160,"y":71},{"x":120,"y":71}]},{"id":"short-3","type":"polygon","points":[{"x":160,"y":35},{"x":200,"y":35},{"x":200,"y":71},{"x":160,"y":71}]},{"id":"short-4","type":"polygon","points":[{"x":200,"y":35},{"x":240,"y":35},{"x":240,"y":71},{"x":200,"y":71}]},{"id":"short-5","type":"polygon","points":[{"x":240,"y":35},{"x":280,"y":35},{"x":280,"y":71},{"x":240,"y":71}]},{"id":"short-6","type":"polygon","points":[{"x":280,"y":35},{"x":320,"y":35},{"x":320,"y":71},{"x":280,"y":71}]},{"id":"short-7","type":"polygon","points":[{"x":320,"y":35},{"x":360,"y":35},{"x":360,"y":71},{"x":320,"y":71}]},{"id":"long-0","type":"polygon","points":[{"x":40,"y":110},{"x":120,"y":110},{"x":120,"y":146},{"x":40,"y":146}]},{"id":"long-1","type":"polygon","points":[{"x":120,"y":110},{"x":200,"y":110},{"x":200,"y":146},{"x":120,"y":146}]},{"id":"long-2","type":"polygon","points":[{"x":200,"y":110},{"x":280,"y":110},{"x":280,"y":146},{"x":200,"y":146}]},{"id":"long-3","type":"polygon","points":[{"x":280,"y":110},{"x":360,"y":110},{"x":360,"y":146},{"x":280,"y":146}]},{"id":"known","type":"segment","x1":41,"y1":27,"x2":41.25,"y2":27,"label":"3 cm"},{"id":"unknown","type":"segment","x1":70,"y1":103,"x2":70.25,"y2":103,"label":"?"}],"altTextAr":"شريطان متساويا الطول؛ الأول مقسّم إلى ثماني قطع متطابقة طول الواحدة 3 سم، والثاني إلى أربع قطع متطابقة مجهولة الطول.","altTextEn":"Two equal-length strips: eight identical short pieces of 3 cm in the first, four identical pieces of unknown length in the second."},"options":[{"value":"24","correct":false},{"value":"6","correct":true},{"value":"2","correct":false},{"value":"3","correct":false}]},{"id":1739,"scene":{"schemaVersion":1,"viewport":{"width":400,"height":200},"objects":[{"id":"first","type":"polygon","points":[{"x":40,"y":40},{"x":232,"y":40},{"x":232,"y":82},{"x":40,"y":82}]},{"id":"second","type":"polygon","points":[{"x":192,"y":100},{"x":344,"y":100},{"x":344,"y":142},{"x":192,"y":142}]},{"id":"left-overlap-guide","type":"segment","x1":192,"y1":82,"x2":192,"y2":100},{"id":"right-overlap-guide","type":"segment","x1":232,"y1":82,"x2":232,"y2":100},{"id":"overlap-dimension","type":"segment","x1":192,"y1":91,"x2":232,"y2":91},{"id":"first-label","type":"segment","x1":110,"y1":31,"x2":110.25,"y2":31,"label":"24 cm"},{"id":"second-label","type":"segment","x1":251,"y1":151,"x2":251.25,"y2":151,"label":"19 cm"},{"id":"overlap-label","type":"segment","x1":192,"y1":171,"x2":192.25,"y2":171,"label":"5 cm"},{"id":"overlap-guide-1","type":"segment","x1":192,"y1":142,"x2":192,"y2":163},{"id":"overlap-guide-2","type":"segment","x1":232,"y1":142,"x2":232,"y2":163},{"id":"overlap-width","type":"segment","x1":192,"y1":163,"x2":232,"y2":163}],"altTextAr":"شريطان مرسومان في صفين متوازيين لتوضيح تراكب طرفيهما؛ الطولان 24 و19 سم، والجزء المشترك 5 سم.","altTextEn":"Two strips drawn in parallel rows to show their overlapping ends; lengths 24 and 19 cm, common interval 5 cm."},"options":[{"value":"38","correct":true},{"value":"43","correct":false},{"value":"33","correct":false},{"value":"14","correct":false}]},{"id":1774,"scene":{"schemaVersion":1,"viewport":{"width":360,"height":330},"objects":[{"id":"x-axis","type":"segment","x1":55,"y1":290,"x2":335,"y2":290},{"id":"y-axis","type":"segment","x1":55,"y1":290,"x2":55,"y2":10},{"id":"feasible","type":"polygon","points":[{"x":55,"y":290},{"x":195,"y":290},{"x":195,"y":206},{"x":55,"y":66}]},{"id":"diagonal","type":"segment","x1":55,"y1":66,"x2":279,"y2":290},{"id":"vertical","type":"segment","x1":195,"y1":290,"x2":195,"y2":38},{"id":"x-name","type":"segment","x1":323,"y1":280,"x2":323.25,"y2":280,"label":"x"},{"id":"y-name","type":"segment","x1":58,"y1":18,"x2":58.25,"y2":18,"label":"y"},{"id":"xt-0","type":"segment","x1":55,"y1":290,"x2":55,"y2":295},{"id":"xl-0","type":"segment","x1":44,"y1":316,"x2":44.25,"y2":316,"label":"0"},{"id":"xt-1","type":"segment","x1":83,"y1":290,"x2":83,"y2":295},{"id":"xl-1","type":"segment","x1":72,"y1":316,"x2":72.25,"y2":316,"label":"1"},{"id":"yt-1","type":"segment","x1":50,"y1":262,"x2":55,"y2":262},{"id":"yl-1","type":"segment","x1":31,"y1":275,"x2":31.25,"y2":275,"label":"1"},{"id":"xt-2","type":"segment","x1":111,"y1":290,"x2":111,"y2":295},{"id":"xl-2","type":"segment","x1":100,"y1":316,"x2":100.25,"y2":316,"label":"2"},{"id":"yt-2","type":"segment","x1":50,"y1":234,"x2":55,"y2":234},{"id":"yl-2","type":"segment","x1":31,"y1":247,"x2":31.25,"y2":247,"label":"2"},{"id":"xt-3","type":"segment","x1":139,"y1":290,"x2":139,"y2":295},{"id":"xl-3","type":"segment","x1":128,"y1":316,"x2":128.25,"y2":316,"label":"3"},{"id":"yt-3","type":"segment","x1":50,"y1":206,"x2":55,"y2":206},{"id":"yl-3","type":"segment","x1":31,"y1":219,"x2":31.25,"y2":219,"label":"3"},{"id":"xt-4","type":"segment","x1":167,"y1":290,"x2":167,"y2":295},{"id":"xl-4","type":"segment","x1":156,"y1":316,"x2":156.25,"y2":316,"label":"4"},{"id":"yt-4","type":"segment","x1":50,"y1":178,"x2":55,"y2":178},{"id":"yl-4","type":"segment","x1":31,"y1":191,"x2":31.25,"y2":191,"label":"4"},{"id":"xt-5","type":"segment","x1":195,"y1":290,"x2":195,"y2":295},{"id":"xl-5","type":"segment","x1":184,"y1":316,"x2":184.25,"y2":316,"label":"5"},{"id":"yt-5","type":"segment","x1":50,"y1":150,"x2":55,"y2":150},{"id":"yl-5","type":"segment","x1":31,"y1":163,"x2":31.25,"y2":163,"label":"5"},{"id":"xt-6","type":"segment","x1":223,"y1":290,"x2":223,"y2":295},{"id":"xl-6","type":"segment","x1":212,"y1":316,"x2":212.25,"y2":316,"label":"6"},{"id":"yt-6","type":"segment","x1":50,"y1":122,"x2":55,"y2":122},{"id":"yl-6","type":"segment","x1":31,"y1":135,"x2":31.25,"y2":135,"label":"6"},{"id":"xt-7","type":"segment","x1":251,"y1":290,"x2":251,"y2":295},{"id":"xl-7","type":"segment","x1":240,"y1":316,"x2":240.25,"y2":316,"label":"7"},{"id":"yt-7","type":"segment","x1":50,"y1":94,"x2":55,"y2":94},{"id":"yl-7","type":"segment","x1":31,"y1":107,"x2":31.25,"y2":107,"label":"7"},{"id":"xt-8","type":"segment","x1":279,"y1":290,"x2":279,"y2":295},{"id":"xl-8","type":"segment","x1":268,"y1":316,"x2":268.25,"y2":316,"label":"8"},{"id":"yt-8","type":"segment","x1":50,"y1":66,"x2":55,"y2":66},{"id":"yl-8","type":"segment","x1":31,"y1":79,"x2":31.25,"y2":79,"label":"8"},{"id":"region","type":"segment","x1":83,"y1":234,"x2":83.25,"y2":234,"label":"R"}],"altTextAr":"محوران إحداثيان ومنطقة R داخل المضلع المحصور بالقيود المعطاة، دون تحديد نقطة القيمة العظمى.","altTextEn":"Coordinate axes and region R bounded by the stated inequalities, without identifying the maximizing point."},"options":[{"value":"24","correct":false},{"value":"16","correct":false},{"value":"15","correct":false},{"value":"21","correct":true}]}]""");
    var pilotDocumentCount = 0;
    foreach (var fixture in pilotFixtures.RootElement.EnumerateArray())
    {
        var problemId = fixture.GetProperty("id").GetInt32();
        var input = fixture.GetProperty("scene");
        Assert(GeometrySceneValidator.TryParse(input.GetRawText(), out var authored),
            $"Pilot {problemId}: authoring scene rejected.");
        var altAr = authored.GetProperty("altTextAr").GetString()!;
        var altEn = authored.GetProperty("altTextEn").GetString()!;
        var storedJson = JsonSerializer.Serialize(new {
            schemaVersion = 1, viewport = authored.GetProperty("viewport"),
            objects = authored.GetProperty("objects")
        });
        Assert(GeometrySceneValidator.TryParseStored(storedJson, altAr, altEn, out var stored),
            $"Pilot {problemId}: persistence contract rejected.");
        Assert(stored.GetProperty("objects").GetArrayLength() ==
            authored.GetProperty("objects").GetArrayLength(),
            $"Pilot {problemId}: scene lost objects.");
        var pilotOptions = fixture.GetProperty("options").EnumerateArray()
            .Select(o => new ProblemDocumentOption(o.GetProperty("value").GetString()!,
                o.GetProperty("correct").GetBoolean())).ToArray();
        Assert(pilotOptions.Length == 4 &&
            fixture.GetProperty("options").EnumerateArray().Count(o => o.GetProperty("correct").GetBoolean()) == 1,
            $"Pilot {problemId}: original choices invalid.");
        foreach (var isArabic in new[] { true, false })
        {
            var alt = isArabic ? altAr : altEn;
            var document = new ProblemDocument(isArabic ? "رسم رياضي" : "Mathematical diagram",
                isArabic ? "اقرأ الرسم." : "Read the diagram.",
                isArabic ? "اختبار تصدير الرسم." : "Diagram export test.",
                isArabic ? "مرحلة" : "Stage", isArabic ? "فئة" : "Topic",
                10, pilotOptions, stored, isArabic, alt);
            var pdf = ProblemDocumentExporter.Create(document, "pdf", CancellationToken.None);
            Assert(pdf.Length > 1000 && Encoding.ASCII.GetString(pdf, 0, 5) == "%PDF-",
                $"Pilot {problemId}: PDF export invalid.");
            pilotDocumentCount++;
            var word = ProblemDocumentExporter.Create(document, "docx", CancellationToken.None);
            using var zip = new ZipArchive(new MemoryStream(word), ZipArchiveMode.Read);
            using var xmlStream = (zip.GetEntry("word/document.xml") ??
                throw new InvalidOperationException($"Pilot {problemId}: missing document.xml")).Open();
            var doc = XDocument.Load(xmlStream);
            var diagram = doc.Descendants().SingleOrDefault(e =>
                e.Name.LocalName == "docPr" && (string?)e.Attribute("descr") == alt);
            Assert(diagram != null, $"Pilot {problemId}: missing localized diagram description.");
            var imageName = (string?)diagram!.Attribute("name");
            Assert(!string.IsNullOrWhiteSpace(imageName), $"Pilot {problemId}: missing image name.");
            using var imageStream = (zip.GetEntry("word/media/" + imageName) ??
                throw new InvalidOperationException($"Pilot {problemId}: diagram image missing")).Open();
            var png = new byte[8];
            imageStream.ReadExactly(png);
            Assert(png.SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }),
                $"Pilot {problemId}: embedded diagram is not PNG.");
            pilotDocumentCount++;
        }
    }
    Assert(pilotDocumentCount == 276, "Expected 69 pilot scenes x 2 languages x 2 formats.");
    Console.WriteLine("PASS: 69 offline pilot scenes persisted and exported into 276 bilingual PDF/Word documents.");
}



var discountStart = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
var discountEnd = discountStart.AddDays(30);
var discountPolicy = new PremiumDiscountEligibility.Policy(
    discountStart, discountEnd, true, 2, 0);
Assert(PremiumDiscountEligibility.Evaluate(discountPolicy, discountStart.AddTicks(-1)) ==
       PremiumDiscountEligibility.Status.Scheduled,
    "Discount must not be usable before its UTC start.");
Assert(PremiumDiscountEligibility.Evaluate(discountPolicy, discountStart) ==
       PremiumDiscountEligibility.Status.Active,
    "Discount must activate at the UTC start instant.");
Assert(PremiumDiscountEligibility.Evaluate(discountPolicy, discountEnd.AddTicks(-1)) ==
       PremiumDiscountEligibility.Status.Active,
    "Discount must remain valid before its UTC end.");
Assert(PremiumDiscountEligibility.Evaluate(discountPolicy, discountEnd) ==
       PremiumDiscountEligibility.Status.Expired,
    "Discount must expire at the exact UTC end instant.");
Assert(PremiumDiscountEligibility.Evaluate(discountPolicy with { Enabled = false }, discountStart) ==
       PremiumDiscountEligibility.Status.Disabled,
    "Disabled discount must never be active.");
Assert(PremiumDiscountEligibility.Evaluate(discountPolicy with { RedemptionCount = 2 }, discountStart) ==
       PremiumDiscountEligibility.Status.Exhausted,
    "Discount must stop after reaching its usage cap.");
Assert(PremiumDiscountEligibility.Evaluate(discountPolicy with { MaxRedemptions = null }, discountStart) ==
       PremiumDiscountEligibility.Status.Active,
    "Discount without a total usage cap should remain eligible within its window.");
try
{
    PremiumDiscountEligibility.Validate(discountPolicy with { EndsAtUtc = discountStart });
    throw new InvalidOperationException("Invalid discount date window was accepted.");
}
catch (ArgumentException) { }

var percentageQuote = PremiumDiscountCalculator.Calculate(
    PremiumDiscountCalculator.AnnualPriceUsd,
    PremiumDiscountCalculator.DiscountKind.Percentage, 20m);
Assert(percentageQuote.SubtotalUsd == 5m && percentageQuote.DiscountUsd == 1m &&
       percentageQuote.TotalUsd == 4m, "20% discount must produce USD 4.00.");
var fixedQuote = PremiumDiscountCalculator.Calculate(
    5m, PremiumDiscountCalculator.DiscountKind.FixedUsd, 10m);
Assert(fixedQuote.DiscountUsd == 5m && fixedQuote.TotalUsd == 0m,
    "Discounts must never produce negative totals.");
try
{
    PremiumDiscountCalculator.Calculate(5m, PremiumDiscountCalculator.DiscountKind.Percentage, 101m);
    throw new InvalidOperationException("Over-100% discount was accepted.");
}
catch (ArgumentOutOfRangeException) { }
Console.WriteLine("PASS: scheduled discount UTC boundaries, disabling, usage caps and safe monetary calculations.");



// Achievement criteria must never award Premium or empty-catalog milestones.
var gradeBadges = MathWorldAPI.Services.StudentBadgeRules.GradeBadges("track_9_","الصف","grade",21,11,5,1,3,10,7,true,true);
Assert(gradeBadges.Single(b=>b.Key.EndsWith("grade_scholar")).Earned,"Odd grade total rounds up to the next whole problem.");
Assert(!gradeBadges.Single(b=>b.Key.EndsWith("grade_champion")).Earned,"Partial completion is not a grade championship.");
Assert(!gradeBadges.Single(b=>b.Key.EndsWith("grade_master")).Earned,"Correct solves are not mastery.");
var freeGradeBadges = MathWorldAPI.Services.StudentBadgeRules.GradeBadges("track_9_","الصف","grade",21,21,21,3,3,10,30,false,true);
Assert(freeGradeBadges.Count(b=>b.Earned)==1&&freeGradeBadges.Single(b=>b.Earned).Key.EndsWith("week_streak"),"Only the explicitly Free streak can be earned without Premium.");
Assert(!MathWorldAPI.Services.StudentBadgeRules.GradeBadges("track_1_","الصف","grade",0,0,0,0,0,0,0,true,true).Any(b=>b.Earned),"Empty grade cannot earn a badge.");
var streakStart = new DateTime(2026,1,1,0,0,0,DateTimeKind.Utc);
Assert(MathWorldAPI.Services.StudentBadgeRules.LongestStreak(new[]{streakStart,streakStart,streakStart.AddDays(1),streakStart.AddDays(3)})==2,"Duplicate attempts and broken days cannot inflate streaks.");

var workbookReport = new StudentPremiumAnalyticsController.StudentAnalyticsReport(
    DateTime.UtcNow, 1, 1, 2, 1, 1, 1, 10, 42,
    new[]
    {
        new StudentPremiumAnalyticsController.CategoryStatistics(
            1, 1, "المرحلة الأولى", "Stage one",
            "=1+2", "Arithmetic", 1, 1, 0, 2, 1, 1, 1, 10, 42)
    });
var xlsx = PremiumAnalyticsXlsxExporter.Create(workbookReport, true);
var sampleWorkbookPath = Environment.GetEnvironmentVariable("MATHWORLD_XLSX_SAMPLE_PATH");
if (!string.IsNullOrWhiteSpace(sampleWorkbookPath))
    File.WriteAllBytes(sampleWorkbookPath, xlsx);
Assert(xlsx.Length > 1000 && xlsx[0] == 0x50 && xlsx[1] == 0x4B,
    "The branded student report must be a real XLSX ZIP.");
using (var archive = new ZipArchive(new MemoryStream(xlsx), ZipArchiveMode.Read))
{
    Assert(archive.Entries.Any(e => e.FullName == "xl/workbook.xml"),
        "The Excel workbook must contain a workbook XML part.");
    // No floating chart frames: WPS previously rendered them as a giant
    // white overlay, making the data sheet appear empty.
    Assert(!archive.Entries.Any(e => e.FullName.StartsWith("xl/charts/", StringComparison.Ordinal)),
        "Progress charting must use editable in-cell data bars, not floating WPS-incompatible charts.");
    foreach (var entry in archive.Entries.Where(e => e.FullName.EndsWith(".xml") ||
                                                       e.FullName.EndsWith(".rels")))
        using (var xml = entry.Open()) XDocument.Load(xml);
    var images = archive.Entries.Where(e => e.FullName.StartsWith("xl/media/") &&
                                            e.FullName.EndsWith(".png")).ToArray();
    Assert(images.Length >= 1, "Excel should embed the approved MathWorld logo.");
    foreach (var image in images)
    {
        using var input = image.Open();
        using var output = new MemoryStream();
        input.CopyTo(output);
        var pixels = output.ToArray();
        var header = Encoding.UTF8.GetBytes($"blob {pixels.Length}\0");
        var hash = Convert.ToHexString(
            SHA1.HashData(header.Concat(pixels).ToArray())).ToLowerInvariant();
        Assert(hash == "c87b96ee1fe1b93d959a53ad1e171cd9b7db209c",
            "Only the exact approved MathWorld logo may be embedded in Excel.");
    }
}
using (var reopened = new ClosedXML.Excel.XLWorkbook(new MemoryStream(xlsx)))
{
    Assert(reopened.Worksheets.Count == 2, "Exactly two editable reporting sheets.");
    var sheet = reopened.Worksheet(1);
    var bars = reopened.Worksheet(2);
    Assert(sheet.RightToLeft && bars.RightToLeft, "Both Arabic tabs must be RTL.");
    Assert(sheet.Cell("A12").GetString() == "المرحلة" &&
           sheet.Cell("B12").GetString() == "الفئة" &&
           sheet.Cell("K12").GetString() == "الوقت بالثواني",
        "Data must have 11 readable Arabic columns, with no IDs.");
    Assert(!Enumerable.Range(1,11).Any(c =>
            sheet.Cell(12,c).GetString().Contains("ID", StringComparison.OrdinalIgnoreCase)),
        "Internal numeric IDs must not appear in student report headers.");
    Assert(sheet.Cell("B13").GetString() == "=1+2" && !sheet.Cell("B13").HasFormula,
        "Untrusted category labels must remain literal text, not Excel formulas.");
    Assert(sheet.Cell("K14").GetDouble() == 42 &&
           sheet.Cell("D14").GetDouble() == 1,
        "Real report totals must remain numeric and accurately typed.");
    Assert(sheet.Cell("B1").GetString().Contains("MathSuper") &&
           sheet.Cell("A6").GetDouble() == 1,
        "Visible report header and metric cards should contain real data.");
    Assert(sheet.Cell("B1").Style.Alignment.Horizontal == ClosedXML.Excel.XLAlignmentHorizontalValues.Right &&
           reopened.Worksheet(2).Cell("B1").Style.Alignment.Horizontal == ClosedXML.Excel.XLAlignmentHorizontalValues.Right,
        "Arabic Excel report headers must be right-aligned.");
    Assert(sheet.Cell("A4").Style.Fill.BackgroundColor == ClosedXML.Excel.XLColor.FromHtml("#0F766E") &&
           sheet.Cell("B1").Style.Fill.BackgroundColor == ClosedXML.Excel.XLColor.FromHtml("#223047"),
        "The workbook should use restrained navy/teal report headings while retaining the official logo.");
    Assert(sheet.Cell("A5").Style.Font.FontColor == ClosedXML.Excel.XLColor.FromHtml("#15803D") &&
           sheet.Cell("G5").Style.Font.FontColor == ClosedXML.Excel.XLColor.FromHtml("#A16207") &&
           sheet.Cell("I5").Style.Font.FontColor == ClosedXML.Excel.XLColor.FromHtml("#B91C1C"),
        "Solved results must be green, points amber, and errors red.");
    Assert(sheet.Cell("D13").Style.Font.FontColor == ClosedXML.Excel.XLColor.FromHtml("#15803D") &&
           sheet.Cell("J13").Style.Font.FontColor == ClosedXML.Excel.XLColor.FromHtml("#A16207"),
        "Actual category metrics must use semantic colors; row 14 is the navy total row.");
    Assert(sheet.ConditionalFormats.Count() >= 2 && bars.ConditionalFormats.Count() >= 2,
        "Summary and statistics tabs must have real cell-based progress bars.");
    Assert(bars.Cell("B9").GetDouble() == 1 && bars.Cell("F9").GetDouble() == 1,
        "The visual statistics must be tied to actual counts.");
}
var englishWorkbook = PremiumAnalyticsXlsxExporter.Create(workbookReport, false);
using (var reopened = new ClosedXML.Excel.XLWorkbook(new MemoryStream(englishWorkbook)))
{
    var sheet = reopened.Worksheet(1);
    Assert(!sheet.RightToLeft &&
           sheet.Cell("A12").GetString() == "Stage" &&
           sheet.Cell("B12").GetString() == "Category",
        "English workbook must use an English-language LTR layout.");
    Assert(sheet.Cell("A13").GetString() == "Stage one" &&
           sheet.Cell("B13").GetString() == "Arithmetic",
        "English workbook must use English stage/category names.");
}
Console.WriteLine("PASS: WPS-safe styled Arabic/English XLSX, logo, numeric metrics and in-cell statistics.");

// Render both languages as real PDF binaries with synthetic-only data,
// verifying the direct-download format independently of a user session.
foreach (var (ar, code) in new[] { (true, "ar"), (false, "en") })
{
    var pdf = PremiumAnalyticsPdfExporter.Create(workbookReport, ar);
    Assert(pdf.Length > 1500 &&
           System.Text.Encoding.ASCII.GetString(pdf, 0, 5) == "%PDF-",
        "PDF must have real document bytes, not HTML or a renamed file.");
    var outputDirectory = Environment.GetEnvironmentVariable("MATHWORLD_REPORT_SAMPLE_DIR");
    if (!string.IsNullOrWhiteSpace(outputDirectory))
    {
        Directory.CreateDirectory(outputDirectory);
        File.WriteAllBytes(Path.Combine(outputDirectory,
            "mathworld-synthetic-premium-report-" + code + ".pdf"), pdf);
    }
}
Console.WriteLine("PASS: native Arabic/English branded Premium PDF generation.");
foreach(var (arabic,language) in new[]{(true,"ar"),(false,"en")})
{
    var exam = new CustomExam { StageId=1,TitleAr="الصف الأول — الأعداد",TitleEn="Grade one — Numbers",
        CertificateStudentName=arabic?"طالب تجريبي":"Sample learner",Score=4,Total=5,PassPercent=70,
        FinishedAtUtc=DateTime.UtcNow,VerificationCode=new string('a',32)};
    var completion=new LearningCertificate { StageId=2,StudentName=exam.CertificateStudentName,
        TitleAr="الأعداد والجبر",TitleEn="Numbers and algebra",TotalProblems=20,RequiredSkills=4,
        IssuedAtUtc=DateTime.UtcNow,VerificationCode=new string('b',32)};
    foreach(var (kind,bytes) in new[]{("exam",PremiumAnalyticsPdfExporter.CreateExamCertificate(exam,arabic)),
        ("completion",PremiumAnalyticsPdfExporter.CreateCertificate(completion,arabic))})
    {
        Assert(bytes.Length>1500&&Encoding.ASCII.GetString(bytes,0,5)=="%PDF-","Real bilingual certificate PDF.");
        var folder=Environment.GetEnvironmentVariable("MATHWORLD_REPORT_SAMPLE_DIR");
        if(!string.IsNullOrWhiteSpace(folder)){Directory.CreateDirectory(folder);File.WriteAllBytes(Path.Combine(folder,$"mathsuper-certificate-{kind}-{language}.pdf"),bytes);}
    }
}
Console.WriteLine("PASS: bilingual exam and completion certificates.");
var verificationCode=new string('a',32);
Assert(PremiumAnalyticsPdfExporter.CertificateVerificationUrl(verificationCode,true,"https://verify.example.org")==
    "https://verify.example.org/api/exam-certificates/verify/"+verificationCode,"Exam verification route must match controller.");
Assert(PremiumAnalyticsPdfExporter.CertificateVerificationUrl(verificationCode,false,"https://verify.example.org")==
    "https://verify.example.org/api/certificates/verify/"+verificationCode,"Completion verification route must match controller.");
Assert(PremiumAnalyticsPdfExporter.CertificateVerificationUrl("invalid",true)==null,"Invalid verification code must not produce a QR.");
Console.WriteLine("PASS: certificate QR route and invalid code handling.");


foreach (var (method, route, action) in new[]
{
    ("POST", "api/admin/curriculum/drafts/{id}/publish", "Publish"),
    ("PUT", "api/admin/premium-codes/{id}/revoke", "Revoke"),
    ("PUT", "api/admin/premium-discounts/{id}/disable", "Disable"),
    ("POST", "api/admin/notifications/learners/{learnerId}", "Notify"),
    ("DELETE", "api/categories/{id}", "Delete"),
    ("POST", "api/categories", "CreateOrSubmit")
})
{
    Assert(PlatformActivityAuditMiddleware.ClassifyAction(method, route) == action,
        $"Wrong audit action label for {method} {route}.");
}
Console.WriteLine("PASS: admin audit labels for publishing, revocation, disable, messaging and legacy category CRUD.");

var realtime = new NotificationStreamBroker();
using var firstInbox = realtime.Subscribe(101);
using var secondInbox = realtime.Subscribe(202);
realtime.Notify(101);
Assert(firstInbox.Reader.TryRead(out _), "Recipient must receive an inbox refresh signal.");
Assert(!secondInbox.Reader.TryRead(out _), "A private notification cannot refresh another user's inbox.");
realtime.Notify(202);
Assert(secondInbox.Reader.TryRead(out _), "Second recipient must receive their own signal.");
firstInbox.Dispose();
realtime.Notify(101);
Assert(!firstInbox.Reader.TryRead(out _), "Disposed SSE listener must no longer receive signals.");
Console.WriteLine("PASS: user-scoped SSE invalidation, no cross-user signals, subscriber disposal.");


var streamBroker = new NotificationStreamBroker();
using var streamOne = streamBroker.TrySubscribe(1042);
using var streamTwo = streamBroker.TrySubscribe(1042);
using var streamThree = streamBroker.TrySubscribe(1042);
using var otherStream = streamBroker.TrySubscribe(1043);
Assert(streamOne is not null && streamTwo is not null &&
       streamThree is not null && otherStream is not null,
    "Three streams per learner plus an independent learner must be allowed.");
Assert(streamBroker.TrySubscribe(1042) is null,
    "A fourth simultaneous SSE connection for one learner must be rejected.");
streamBroker.Notify(1042);
Assert(streamOne!.Reader.TryRead(out _) && streamTwo!.Reader.TryRead(out _) &&
       streamThree!.Reader.TryRead(out _),
    "Authenticated listener tabs must receive their own refresh hints.");
Assert(!otherStream!.Reader.TryRead(out _),
    "A notice must never be delivered to a different user's SSE channel.");
streamThree.Dispose();
using var reopenedStream = streamBroker.TrySubscribe(1042);
Assert(reopenedStream is not null,
    "Disposing a listener must release the concurrent connection slot.");
Console.WriteLine("PASS: notification stream isolation, per-account connection caps and release.");

// Long-lived notification streams must not be reported as slow API processing.
var telemetryLog = new RecordingTelemetryLogger();
var telemetryOptions = new Microsoft.Extensions.Configuration.ConfigurationManager();
telemetryOptions["Monitoring:SlowRequestThresholdMs"] = "1";

var sseTelemetry = new RequestTelemetryMiddleware(
    async http =>
    {
        await Task.Delay(12);
        http.Response.StatusCode = StatusCodes.Status200OK;
        http.Response.ContentType = "text/event-stream; charset=utf-8";
    },
    telemetryLog,
    telemetryOptions);
await sseTelemetry.InvokeAsync(new DefaultHttpContext());
Assert(telemetryLog.Levels.Contains(LogLevel.Debug) &&
       !telemetryLog.Levels.Contains(LogLevel.Warning),
    "A healthy long-lived SSE response must not trigger slow-request warnings.");

telemetryLog.Levels.Clear();
var ordinaryTelemetry = new RequestTelemetryMiddleware(
    async http =>
    {
        await Task.Delay(12);
        http.Response.StatusCode = StatusCodes.Status200OK;
        http.Response.ContentType = "application/json";
    },
    telemetryLog,
    telemetryOptions);
await ordinaryTelemetry.InvokeAsync(new DefaultHttpContext());
Assert(telemetryLog.Levels.Contains(LogLevel.Warning),
    "Genuinely slow ordinary HTTP requests must still trigger warnings.");

telemetryLog.Levels.Clear();
var errorTelemetry = new RequestTelemetryMiddleware(
    async http =>
    {
        await Task.Delay(12);
        http.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
        http.Response.ContentType = "text/event-stream";
    },
    telemetryLog,
    telemetryOptions);
await errorTelemetry.InvokeAsync(new DefaultHttpContext());
Assert(telemetryLog.Levels.Contains(LogLevel.Error),
    "SSE endpoint server errors must remain error-level telemetry.");
Console.WriteLine("PASS: SSE lifetime excluded from slow API warnings; ordinary slowness and server errors retained.");

// Mock transport: no real CAPTCHA requests or provider credentials in CI.
var captchaConfig = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>()).Build();
var captchaFactory = new CaptchaMockFactory();
var captcha = new AuthCaptchaService(captchaFactory, captchaConfig);
Assert(await captcha.VerifyAsync("login", null, default) && captchaFactory.Calls == 0, "Disabled guard preserves legacy clients.");
captchaConfig["MathWorldCaptcha:Enabled"] = "true";
Assert(!await captcha.VerifyAsync("login", "token", default) && captchaFactory.Calls == 0, "Missing configuration fails closed.");
captchaConfig["MathWorldCaptcha:SecretKey"] = "test-only";
captchaConfig["MathWorldCaptcha:Hostname"] = "mathworld.example";
Assert(!await captcha.VerifyAsync("login", null, default) && !await captcha.VerifyAsync("login", new string('a',2049), default), "Missing or oversized token rejected.");
Assert(await captcha.VerifyAsync("login", "valid", default), "Valid action and hostname accepted.");
Assert(!await captcha.VerifyAsync("login", "valid", default) && captchaFactory.Calls == 1, "Local replay rejected before provider call.");
Assert(!await captcha.VerifyAsync("register", "wrong-action", default), "Wrong action rejected.");
captchaFactory.Payload = """{"success":true,"hostname":"other.example","action":"login"}""";
Assert(!await captcha.VerifyAsync("login", "wrong-host", default), "Wrong hostname rejected.");
captchaFactory.Payload = """{"success":false}""";
Assert(!await captcha.VerifyAsync("login", "invalid", default), "Provider rejection fails closed.");
captchaFactory.Payload = "not json";
Assert(!await captcha.VerifyAsync("login", "bad-json", default), "Malformed provider response fails closed.");
captchaFactory.Fail = true;
Assert(!await captcha.VerifyAsync("login", "unavailable", default), "Network failure fails closed.");
Console.WriteLine("PASS: optional CAPTCHA guard, configuration, token bounds, action/hostname, replay and transport failure.");

internal sealed class CaptchaMockFactory : IHttpClientFactory
{
    public int Calls;
    public bool Fail;
    public string Payload = """{"success":true,"hostname":"mathworld.example","action":"login"}""";
    public HttpClient CreateClient(string name) => new(new Handler(this));
    private sealed class Handler(CaptchaMockFactory owner) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            owner.Calls++;
            if (owner.Fail) throw new HttpRequestException("mock failure");
            return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            { Content = new StringContent(owner.Payload, System.Text.Encoding.UTF8, "application/json") });
        }
    }
}

internal sealed class RecordingTelemetryLogger : ILogger<RequestTelemetryMiddleware>
{
    public List<LogLevel> Levels { get; } = new();

    public bool IsEnabled(LogLevel logLevel) => true;

    public IDisposable BeginScope<TState>(TState state) where TState : notnull
        => new TelemetryLogScope();

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        Levels.Add(logLevel);
    }

    private sealed class TelemetryLogScope : IDisposable
    {
        public void Dispose() { }
    }
}

internal sealed class GmailMockFactory : IHttpClientFactory
{
    public int TokenCalls,SendCalls;
    public System.Net.HttpStatusCode TokenStatus=System.Net.HttpStatusCode.OK,SendStatus=System.Net.HttpStatusCode.OK;
    public string Mime="";
    public HttpClient CreateClient(string name)=>name=="GmailTransactional"?new(new Handler(this)):throw new InvalidOperationException("Unexpected provider");
    private sealed class Handler(GmailMockFactory owner):HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct)
        {
            var uri=request.RequestUri!.AbsoluteUri;
            var payload=await request.Content!.ReadAsStringAsync(ct);
            if(uri=="https://oauth2.googleapis.com/token")
            {
                owner.TokenCalls++;
                if(!payload.Contains("grant_type=refresh_token")||!payload.Contains("refresh_token=mock-refresh"))throw new InvalidOperationException("Invalid token request");
                return new(owner.TokenStatus){Content=new StringContent("""{"access_token":"mock-access"}""")};
            }
            if(uri!="https://gmail.googleapis.com/gmail/v1/users/me/messages/send"||request.Headers.Authorization?.Parameter!="mock-access")throw new InvalidOperationException("Unexpected Gmail endpoint or auth");
            owner.SendCalls++;
            using var json=JsonDocument.Parse(payload);
            var raw=json.RootElement.GetProperty("raw").GetString()!.Replace('-','+').Replace('_','/');
            raw=raw.PadRight((raw.Length+3)/4*4,'=');
            owner.Mime=Encoding.UTF8.GetString(Convert.FromBase64String(raw));
            return new(owner.SendStatus){Content=new StringContent("""{"id":"mock-message"}""")};
        }
    }
}
