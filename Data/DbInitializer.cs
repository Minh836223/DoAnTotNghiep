using Microsoft.EntityFrameworkCore;
using SmartTutor.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SmartTutor.Data
{
    public static class DbInitializer
    {
        private const string MeetLink = "https://meet.google.com/abc-defg-hij";
        private const string YoutubeLink = "https://www.youtube.com/watch?v=dQw4w9WgXcQ";

        public static void Initialize(ApplicationDbContext context)
        {
            context.Database.Migrate();

            if (!context.Users.Any(u => u.Role == UserRole.Admin))
            {
                context.Users.Add(new User
                {
                    FullName = "System Administrator",
                    Email = "admin@smarttutor.local",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@123"),
                    Role = UserRole.Admin,
                    CreatedAt = DateTime.Now
                });
                context.SaveChanges();
            }

            var nameMap = new Dictionary<string, (string Name, string Desc)>
            {
                ["Programming"]  = ("Láº­p trÃ¬nh",             "CÃ¡c khÃ³a há»c phÃ¡t triá»ƒn pháº§n má»m vÃ  láº­p trÃ¬nh."),
                ["Data Science"] = ("Khoa há»c Dá»¯ liá»‡u",      "PhÃ¢n tÃ­ch dá»¯ liá»‡u, há»c mÃ¡y vÃ  trÃ­ tuá»‡ nhÃ¢n táº¡o."),
                ["Design"]       = ("Thiáº¿t káº¿",              "UI/UX, thiáº¿t káº¿ Ä‘á»“ há»a vÃ  chá»‰nh sá»­a video."),
                ["Business"]     = ("Kinh doanh & PhÃ¢n tÃ­ch","Quáº£n lÃ½, marketing, tÃ i chÃ­nh vÃ  phÃ¢n tÃ­ch nghiá»‡p vá»¥ (BA).")
            };

            if (!context.Categories.Any())
            {
                foreach (var kv in nameMap.Values)
                    context.Categories.Add(new Category { CategoryName = kv.Name, Description = kv.Desc });
                context.SaveChanges();
            }
            else
            {
                bool changed = false;
                foreach (var cat in context.Categories.ToList())
                {
                    if (nameMap.TryGetValue(cat.CategoryName, out var vn))
                    {
                        cat.CategoryName = vn.Name;
                        cat.Description  = vn.Desc;
                        changed = true;
                    }
                }
                if (changed) context.SaveChanges();
            }

            var existingCourseNames = context.Courses.Select(c => c.CourseName).ToHashSet();

            var catLT   = context.Categories.First(c => c.CategoryName == "Láº­p trÃ¬nh");
            var catDS   = context.Categories.First(c => c.CategoryName == "Khoa há»c Dá»¯ liá»‡u");
            var catTK   = context.Categories.First(c => c.CategoryName == "Thiáº¿t káº¿");
            var catBA   = context.Categories.First(c => c.CategoryName == "Kinh doanh & PhÃ¢n tÃ­ch");

            var csharp = new Course
            {
                CourseName  = "Láº­p trÃ¬nh C# tá»« CÆ¡ báº£n Ä‘áº¿n NÃ¢ng cao",
                Description = "KhÃ³a há»c toÃ n diá»‡n vá» ngÃ´n ngá»¯ C# trÃªn ná»n táº£ng .NET, tá»« cÃº phÃ¡p cÆ¡ báº£n, OOP, LINQ, xá»­ lÃ½ báº¥t Ä‘á»“ng bá»™ Ä‘áº¿n Entity Framework Core vÃ  xÃ¢y dá»±ng á»©ng dá»¥ng thá»±c táº¿.",
                Thumbnail   = "/images/courses/programming.png",
                Price       = 1500000,
                IsActive    = true,
                CategoryID  = catLT.CategoryID,
                Category    = "Láº­p trÃ¬nh",
                Tags        = "C#,OOP,.NET,LINQ,EF Core,Backend",
                Lessons = new List<Lesson>
                {
                    new Lesson { OrderNumber = 1,  Title = "Giá»›i thiá»‡u C# vÃ  ná»n táº£ng .NET",           Description = "- .NET lÃ  gÃ¬? Lá»‹ch sá»­ vÃ  cÃ¡c phiÃªn báº£n\n- CÃ i Ä‘áº·t Visual Studio / VS Code\n- Cáº¥u trÃºc má»™t chÆ°Æ¡ng trÃ¬nh C# Ä‘Æ¡n giáº£n\n- Viáº¿t chÆ°Æ¡ng trÃ¬nh \"Hello World\" Ä‘áº§u tiÃªn",                                                                                            MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,1,8,0,0) },
                    new Lesson { OrderNumber = 2,  Title = "Biáº¿n, Kiá»ƒu dá»¯ liá»‡u vÃ  ToÃ¡n tá»­",           Description = "- CÃ¡c kiá»ƒu dá»¯ liá»‡u cÆ¡ báº£n: int, float, double, string, bool, char\n- Khai bÃ¡o vÃ  gÃ¡n biáº¿n (var, const)\n- ToÃ¡n tá»­ sá»‘ há»c, so sÃ¡nh, logic\n- Type casting: implicit vÃ  explicit",                                                                                MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,3,8,0,0) },
                    new Lesson { OrderNumber = 3,  Title = "Cáº¥u trÃºc Ä‘iá»u kiá»‡n",                        Description = "- Lá»‡nh if / else if / else\n- ToÃ¡n tá»­ ba ngÃ´i (ternary)\n- Switch / switch expression (C# 8+)\n- BÃ i táº­p: PhÃ¢n loáº¡i Ä‘iá»ƒm há»c sinh",                                                                                                                           MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,5,8,0,0) },
                    new Lesson { OrderNumber = 4,  Title = "VÃ²ng láº·p",                                  Description = "- VÃ²ng láº·p for, while, do-while\n- Lá»‡nh break vÃ  continue\n- VÃ²ng láº·p lá»“ng nhau (nested loop)\n- BÃ i táº­p: In báº£ng cá»­u chÆ°Æ¡ng, tam giÃ¡c sá»‘",                                                                                                                   MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,7,8,0,0) },
                    new Lesson { OrderNumber = 5,  Title = "Máº£ng (Array) vÃ  Chuá»—i (String)",            Description = "- Khai bÃ¡o vÃ  khá»Ÿi táº¡o máº£ng 1 chiá»u, Ä‘a chiá»u\n- CÃ¡c thao tÃ¡c chuá»—i: Split, Trim, Contains, Replace\n- Lá»›p StringBuilder\n- BÃ i táº­p: Sáº¯p xáº¿p máº£ng, xá»­ lÃ½ chuá»—i",                                                                                             MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,9,8,0,0) },
                    new Lesson { OrderNumber = 6,  Title = "Class vÃ  Object",                            Description = "- Class lÃ  gÃ¬? Object lÃ  gÃ¬?\n- Thuá»™c tÃ­nh (Property), PhÆ°Æ¡ng thá»©c (Method)\n- Constructor vÃ  Destructor\n- Tá»« khÃ³a this",                                                                                                                                   MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,11,8,0,0) },
                    new Lesson { OrderNumber = 7,  Title = "TÃ­nh Ä‘Ã³ng gÃ³i (Encapsulation)",             Description = "- Access modifiers: public, private, protected, internal\n- Property vá»›i get/set\n- Auto-implemented properties\n- BÃ i táº­p: XÃ¢y dá»±ng class BankAccount",                                                                                                       MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,13,8,0,0) },
                    new Lesson { OrderNumber = 8,  Title = "TÃ­nh káº¿ thá»«a (Inheritance)",               Description = "- Káº¿ thá»«a Ä‘Æ¡n trong C#\n- Tá»« khÃ³a base, override, virtual\n- Sealed class\n- BÃ i táº­p: PhÃ¢n cáº¥p nhÃ¢n viÃªn (Employee, Manager)",                                                                                                                              MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,15,8,0,0) },
                    new Lesson { OrderNumber = 9,  Title = "TÃ­nh Ä‘a hÃ¬nh (Polymorphism)",               Description = "- Method overloading vÃ  overriding\n- Abstract class vÃ  abstract method\n- á»¨ng dá»¥ng Ä‘a hÃ¬nh trong thiáº¿t káº¿ há»‡ thá»‘ng\n- BÃ i táº­p: Há»‡ thá»‘ng tÃ­nh lÆ°Æ¡ng Ä‘a hÃ¬nh",                                                                                               MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,17,8,0,0) },
                    new Lesson { OrderNumber = 10, Title = "Interface",                                  Description = "- Äá»‹nh nghÄ©a vÃ  implement Interface\n- Multiple interface implementation\n- Interface vs Abstract Class\n- BÃ i táº­p: Interface IShape, tÃ­nh diá»‡n tÃ­ch cÃ¡c hÃ¬nh",                                                                                                MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,19,8,0,0) },
                    new Lesson { OrderNumber = 11, Title = "Namespace, Enum vÃ  Struct",                  Description = "- Tá»• chá»©c code vá»›i Namespace\n- Kiá»ƒu liá»‡t kÃª Enum\n- Struct vs Class\n- BÃ i táº­p: Enum tráº¡ng thÃ¡i Ä‘Æ¡n hÃ ng",                                                                                                                                               MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,21,8,0,0) },
                    new Lesson { OrderNumber = 12, Title = "Static, Partial Class vÃ  Extension Method",  Description = "- Static member vÃ  static class\n- Partial class\n- Extension method\n- BÃ i táº­p: Má»Ÿ rá»™ng class String",                                                                                                                                                    MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,23,8,0,0) },
                    new Lesson { OrderNumber = 13, Title = "Xá»­ lÃ½ ngoáº¡i lá»‡ (Exception Handling)",       Description = "- try / catch / finally\n- CÃ¡c loáº¡i Exception phá»• biáº¿n\n- Táº¡o Custom Exception\n- BÃ i táº­p: Xá»­ lÃ½ lá»—i nháº­p liá»‡u",                                                                                                                                           MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,25,8,0,0) },
                    new Lesson { OrderNumber = 14, Title = "Collections â€“ List vÃ  Dictionary",           Description = "- List<T>: Add, Remove, Find, Sort\n- Dictionary<K,V>: CRUD\n- Khi nÃ o dÃ¹ng List vs Dictionary\n- BÃ i táº­p: Quáº£n lÃ½ danh sÃ¡ch sinh viÃªn",                                                                                                                  MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,27,8,0,0) },
                    new Lesson { OrderNumber = 15, Title = "Collections â€“ Queue, Stack, HashSet",        Description = "- Queue: FIFO â€“ á»©ng dá»¥ng hÃ ng chá»\n- Stack: LIFO â€“ á»©ng dá»¥ng lá»‹ch sá»­ thao tÃ¡c\n- HashSet: Táº­p há»£p khÃ´ng trÃ¹ng láº·p\n- BÃ i táº­p: Kiá»ƒm tra chuá»—i palindrome vá»›i Stack",                                                                                     MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,29,8,0,0) },
                    new Lesson { OrderNumber = 16, Title = "Generics",                                   Description = "- Generic class vÃ  generic method\n- Constraints (where T : class, new())\n- Lá»£i Ã­ch cá»§a Generic trong thiáº¿t káº¿ thÆ° viá»‡n\n- BÃ i táº­p: XÃ¢y dá»±ng lá»›p Repository<T>",                                                                                         MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,1,8,0,0) },
                    new Lesson { OrderNumber = 17, Title = "Delegates, Events vÃ  Lambda",                Description = "- Delegate lÃ  gÃ¬? Func, Action, Predicate\n- Event vÃ  event handler\n- Lambda expression\n- BÃ i táº­p: Bá»™ lá»c danh sÃ¡ch vá»›i Predicate",                                                                                                                     MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,3,8,0,0) },
                    new Lesson { OrderNumber = 18, Title = "LINQ â€“ Truy váº¥n táº­p há»£p dá»¯ liá»‡u",          Description = "- LINQ lÃ  gÃ¬? Query syntax vs Method syntax\n- Where, Select, OrderBy, GroupBy, Join\n- Deferred execution\n- BÃ i táº­p: Lá»c vÃ  thá»‘ng kÃª danh sÃ¡ch Ä‘iá»ƒm",                                                                                                   MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,5,8,0,0) },
                    new Lesson { OrderNumber = 19, Title = "LINQ NÃ¢ng cao",                              Description = "- SelectMany, Aggregate, Zip\n- Anonymous types vÃ  object initializers\n- LINQ to XML cÆ¡ báº£n\n- BÃ i táº­p: Tá»•ng há»£p bÃ¡o cÃ¡o bÃ¡n hÃ ng",                                                                                                                       MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,7,8,0,0) },
                    new Lesson { OrderNumber = 20, Title = "LÃ m viá»‡c vá»›i File vÃ  ThÆ° má»¥c",              Description = "- Äá»c/ghi file text vá»›i StreamReader/StreamWriter\n- File vÃ  Directory class\n- Xá»­ lÃ½ file JSON vá»›i System.Text.Json\n- BÃ i táº­p: LÆ°u vÃ  Ä‘á»c danh sÃ¡ch sáº£n pháº©m tá»« JSON",                                                                                  MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,9,8,0,0) },
                    new Lesson { OrderNumber = 21, Title = "Serialization vÃ  JSON",                      Description = "- JSON Serialization / Deserialization\n- Thuá»™c tÃ­nh [JsonPropertyName], [JsonIgnore]\n- LÃ m viá»‡c vá»›i file cáº¥u hÃ¬nh appsettings.json\n- BÃ i táº­p: Äá»c cáº¥u hÃ¬nh vÃ  parse dá»¯ liá»‡u API máº«u",                                                                  MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,11,8,0,0) },
                    new Lesson { OrderNumber = 22, Title = "Async / Await cÆ¡ báº£n",                       Description = "- Táº¡i sao cáº§n láº­p trÃ¬nh báº¥t Ä‘á»“ng bá»™?\n- Task vÃ  Task<T>\n- async / await pattern\n- BÃ i táº­p: Gá»i API giáº£ láº­p vá»›i HttpClient",                                                                                                                              MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,13,8,0,0) },
                    new Lesson { OrderNumber = 23, Title = "Xá»­ lÃ½ song song vá»›i Task",                   Description = "- Task.Run, Task.WhenAll, Task.WhenAny\n- CancellationToken\n- Deadlock vÃ  cÃ¡ch trÃ¡nh\n- BÃ i táº­p: Táº£i song song nhiá»u URL",                                                                                                                                MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,15,8,0,0) },
                    new Lesson { OrderNumber = 24, Title = "HttpClient vÃ  gá»i REST API",                 Description = "- HttpClient cÆ¡ báº£n\n- GET / POST / PUT / DELETE\n- Deserialize JSON response\n- BÃ i táº­p: Gá»i API tháº­t (JSONPlaceholder/OpenWeatherMap)",                                                                                                                  MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,17,8,0,0) },
                    new Lesson { OrderNumber = 25, Title = "Giá»›i thiá»‡u Entity Framework Core",           Description = "- ORM lÃ  gÃ¬? EF Core vs ADO.NET\n- Code-First vs Database-First\n- CÃ i Ä‘áº·t NuGet vÃ  cáº¥u hÃ¬nh DbContext\n- Táº¡o Migration Ä‘áº§u tiÃªn",                                                                                                                        MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,19,8,0,0) },
                    new Lesson { OrderNumber = 26, Title = "CRUD vá»›i Entity Framework Core",             Description = "- Add, SaveChanges, Find, Remove\n- Truy váº¥n vá»›i LINQ to EF\n- Tracking vs No-Tracking query\n- BÃ i táº­p: Quáº£n lÃ½ sáº£n pháº©m vá»›i DB",                                                                                                                        MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,21,8,0,0) },
                    new Lesson { OrderNumber = 27, Title = "Quan há»‡ trong EF Core",                      Description = "- One-to-Many, Many-to-Many\n- Fluent API vs Data Annotations\n- Include (Eager Loading)\n- BÃ i táº­p: Há»‡ thá»‘ng Ä‘Æ¡n hÃ ng â€“ sáº£n pháº©m",                                                                                                                       MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,23,8,0,0) },
                    new Lesson { OrderNumber = 28, Title = "Repository Pattern vÃ  Unit of Work",         Description = "- Táº¡i sao cáº§n Repository Pattern?\n- XÃ¢y dá»±ng IRepository<T> vÃ  implementation\n- Unit of Work pattern\n- BÃ i táº­p: Refactor há»‡ thá»‘ng quáº£n lÃ½ Ä‘Æ¡n hÃ ng",                                                                                                  MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,25,8,0,0) },
                    new Lesson { OrderNumber = 29, Title = "Dá»± Ã¡n: á»¨ng dá»¥ng quáº£n lÃ½ ThÆ° viá»‡n",          Description = "- Thiáº¿t káº¿ class diagram: SÃ¡ch, ThÃ nh viÃªn, MÆ°á»£n tráº£\n- Ãp dá»¥ng OOP + LINQ + EF Core\n- Xá»­ lÃ½ ngoáº¡i lá»‡ vÃ  validation Ä‘áº§y Ä‘á»§\n- Demo vÃ  code review",                                                                                                     MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,27,8,0,0) },
                    new Lesson { OrderNumber = 30, Title = "Best Practices vÃ  HÆ°á»›ng phÃ¡t triá»ƒn tiáº¿p",   Description = "- Clean Code trong C#: naming convention, DRY, SOLID\n- NuGet packages phá»• biáº¿n nÃªn biáº¿t\n- Lá»™ trÃ¬nh tiáº¿p theo: ASP.NET Core MVC / Web API\n- Tá»•ng káº¿t khÃ³a há»c vÃ  Q&A",                                                                                  MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,29,8,0,0) },
                }
            };

            var python = new Course
            {
                CourseName  = "Láº­p trÃ¬nh Python cÆ¡ báº£n",
                Description = "KhÃ³a há»c Python dÃ nh cho ngÆ°á»i má»›i báº¯t Ä‘áº§u, tá»« cÃº phÃ¡p cÆ¡ báº£n Ä‘áº¿n xá»­ lÃ½ dá»¯ liá»‡u vÃ  tá»± Ä‘á»™ng hÃ³a vá»›i Python.",
                Thumbnail   = "/images/courses/programming.png",
                Price       = 1200000,
                IsActive    = true,
                CategoryID  = catLT.CategoryID,
                Category    = "Láº­p trÃ¬nh",
                Tags        = "Python,OOP,Automation,Script",
                Lessons = new List<Lesson>
                {
                    new Lesson { OrderNumber = 1, Title = "Giá»›i thiá»‡u Python vÃ  mÃ´i trÆ°á»ng láº­p trÃ¬nh",  Description = "- Python lÃ  gÃ¬? á»¨ng dá»¥ng thá»±c táº¿\n- CÃ i Ä‘áº·t Python vÃ  VSCode\n- Cháº¡y script Python Ä‘áº§u tiÃªn\n- Jupyter Notebook cÆ¡ báº£n", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,2,8,0,0) },
                    new Lesson { OrderNumber = 2, Title = "Biáº¿n, kiá»ƒu dá»¯ liá»‡u vÃ  toÃ¡n tá»­",              Description = "- int, float, str, bool\n- f-string vÃ  format chuá»—i\n- ToÃ¡n tá»­ sá»‘ há»c, so sÃ¡nh, logic\n- input() vÃ  print()", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,4,8,0,0) },
                    new Lesson { OrderNumber = 3, Title = "Cáº¥u trÃºc Ä‘iá»u kiá»‡n vÃ  vÃ²ng láº·p",             Description = "- if / elif / else\n- for, while, break, continue\n- List comprehension\n- BÃ i táº­p: FizzBuzz, sá»‘ nguyÃªn tá»‘", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,6,8,0,0) },
                    new Lesson { OrderNumber = 4, Title = "HÃ m (Function)",                              Description = "- Äá»‹nh nghÄ©a hÃ m, tham sá»‘, return\n- *args vÃ  **kwargs\n- Lambda function\n- Scope: local vÃ  global", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,8,8,0,0) },
                    new Lesson { OrderNumber = 5, Title = "List, Tuple, Set vÃ  Dictionary",              Description = "- Thao tÃ¡c vá»›i List, Tuple, Set\n- Dictionary: CRUD\n- Nested collections\n- BÃ i táº­p: Quáº£n lÃ½ danh báº¡ Ä‘iá»‡n thoáº¡i", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,10,8,0,0) },
                }
            };

            var datascience = new Course
            {
                CourseName  = "Khoa há»c Dá»¯ liá»‡u vá»›i Python",
                Description = "KhÃ³a há»c Data Science toÃ n diá»‡n: phÃ¢n tÃ­ch dá»¯ liá»‡u vá»›i Pandas, trá»±c quan hÃ³a vá»›i Matplotlib/Seaborn vÃ  xÃ¢y dá»±ng mÃ´ hÃ¬nh Machine Learning vá»›i Scikit-learn.",
                Thumbnail   = "/images/courses/datascience.png",
                Price       = 2000000,
                IsActive    = true,
                CategoryID  = catDS.CategoryID,
                Category    = "Khoa há»c Dá»¯ liá»‡u",
                Tags        = "Python,Pandas,Scikit-learn,Machine Learning,Data Analysis",
                Lessons = new List<Lesson>
                {
                    new Lesson { OrderNumber = 1, Title = "Giá»›i thiá»‡u Data Science vÃ  há»‡ sinh thÃ¡i Python", Description = "- Data Science lÃ  gÃ¬? Lá»™ trÃ¬nh há»c\n- CÃ i Ä‘áº·t Anaconda, Jupyter\n- Numpy cÆ¡ báº£n: máº£ng, phÃ©p tÃ­nh ma tráº­n\n- BÃ i táº­p: PhÃ¢n tÃ­ch máº£ng sá»‘ há»c", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,2,9,0,0) },
                    new Lesson { OrderNumber = 2, Title = "Pandas â€“ PhÃ¢n tÃ­ch dá»¯ liá»‡u báº£ng",                Description = "- DataFrame vÃ  Series\n- Äá»c CSV/Excel, lá»c, sáº¯p xáº¿p dá»¯ liá»‡u\n- Xá»­ lÃ½ giÃ¡ trá»‹ thiáº¿u (NaN)\n- BÃ i táº­p: PhÃ¢n tÃ­ch bá»™ dá»¯ liá»‡u Titanic", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,5,9,0,0) },
                    new Lesson { OrderNumber = 3, Title = "Trá»±c quan hÃ³a dá»¯ liá»‡u",                          Description = "- Matplotlib: line, bar, scatter, pie chart\n- Seaborn: heatmap, boxplot, pairplot\n- Plotly: biá»ƒu Ä‘á»“ tÆ°Æ¡ng tÃ¡c\n- BÃ i táº­p: Dashboard phÃ¢n tÃ­ch doanh thu", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,8,9,0,0) },
                    new Lesson { OrderNumber = 4, Title = "Machine Learning cÆ¡ báº£n vá»›i Scikit-learn",       Description = "- Supervised vs Unsupervised Learning\n- Linear Regression\n- Train/Test Split, Cross Validation\n- BÃ i táº­p: Dá»± Ä‘oÃ¡n giÃ¡ nhÃ ", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,11,9,0,0) },
                    new Lesson { OrderNumber = 5, Title = "PhÃ¢n loáº¡i vÃ  Ä‘Ã¡nh giÃ¡ mÃ´ hÃ¬nh",                  Description = "- Logistic Regression, Decision Tree, Random Forest\n- Confusion Matrix, Precision, Recall, F1\n- Hyperparameter tuning vá»›i GridSearchCV\n- BÃ i táº­p: PhÃ¢n loáº¡i email spam", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,14,9,0,0) },
                }
            };

            var deeplearning = new Course
            {
                CourseName  = "TrÃ­ tuá»‡ NhÃ¢n táº¡o vÃ  Deep Learning",
                Description = "KhÃ³a há»c AI/Deep Learning: tá»« máº¡ng nÆ¡-ron nhÃ¢n táº¡o, CNN, RNN Ä‘áº¿n xÃ¢y dá»±ng á»©ng dá»¥ng AI thá»±c táº¿ vá»›i TensorFlow vÃ  Keras.",
                Thumbnail   = "/images/courses/datascience.png",
                Price       = 2500000,
                IsActive    = true,
                CategoryID  = catDS.CategoryID,
                Category    = "Khoa há»c Dá»¯ liá»‡u",
                Tags        = "AI,Deep Learning,TensorFlow,Keras,CNN,RNN",
                Lessons = new List<Lesson>
                {
                    new Lesson { OrderNumber = 1, Title = "Giá»›i thiá»‡u AI vÃ  Neural Network",        Description = "- AI, ML, DL â€“ phÃ¢n biá»‡t vÃ  quan há»‡\n- Máº¡ng nÆ¡-ron nhÃ¢n táº¡o (ANN)\n- HÃ m kÃ­ch hoáº¡t: ReLU, Sigmoid, Softmax\n- BÃ i táº­p: Hiá»ƒu forward propagation", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,3,9,0,0) },
                    new Lesson { OrderNumber = 2, Title = "TensorFlow vÃ  Keras cÆ¡ báº£n",             Description = "- CÃ i Ä‘áº·t TensorFlow\n- XÃ¢y dá»±ng mÃ´ hÃ¬nh Sequential\n- Compile, fit, evaluate\n- BÃ i táº­p: PhÃ¢n loáº¡i áº£nh MNIST (chá»¯ sá»‘ viáº¿t tay)", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,6,9,0,0) },
                    new Lesson { OrderNumber = 3, Title = "Máº¡ng tÃ­ch cháº­p (CNN)",                   Description = "- Convolutional Layer, Pooling Layer\n- Kiáº¿n trÃºc CNN phá»• biáº¿n (VGG, ResNet)\n- Transfer Learning\n- BÃ i táº­p: PhÃ¢n loáº¡i áº£nh mÃ¨o/chÃ³", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,9,9,0,0) },
                    new Lesson { OrderNumber = 4, Title = "Máº¡ng há»“i tiáº¿p (RNN/LSTM)",               Description = "- RNN vÃ  váº¥n Ä‘á» Vanishing Gradient\n- LSTM vÃ  GRU\n- á»¨ng dá»¥ng xá»­ lÃ½ chuá»—i thá»i gian\n- BÃ i táº­p: Dá»± Ä‘oÃ¡n giÃ¡ cá»• phiáº¿u", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,12,9,0,0) },
                    new Lesson { OrderNumber = 5, Title = "Dá»± Ã¡n tá»•ng káº¿t â€“ Chatbot AI Ä‘Æ¡n giáº£n",   Description = "- XÃ¢y dá»±ng chatbot vá»›i NLP + LSTM\n- Tiá»n xá»­ lÃ½ vÄƒn báº£n (tokenize, padding)\n- Training vÃ  deployment\n- Demo sáº£n pháº©m cuá»‘i khÃ³a", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,15,9,0,0) },
                }
            };

            var uiux = new Course
            {
                CourseName  = "UI/UX Design cÆ¡ báº£n vá»›i Figma",
                Description = "KhÃ³a há»c thiáº¿t káº¿ giao diá»‡n vÃ  tráº£i nghiá»‡m ngÆ°á»i dÃ¹ng vá»›i Figma â€“ tá»« nguyÃªn lÃ½ thiáº¿t káº¿, wireframe, prototype Ä‘áº¿n design system.",
                Thumbnail   = "/images/courses/design.png",
                Price       = 1000000,
                IsActive    = true,
                CategoryID  = catTK.CategoryID,
                Category    = "Thiáº¿t káº¿",
                Tags        = "Figma,UI,UX,Wireframe,Prototype,Design System",
                Lessons = new List<Lesson>
                {
                    new Lesson { OrderNumber = 1, Title = "Giá»›i thiá»‡u UI/UX vÃ  Figma",                 Description = "- UI vs UX â€“ khÃ¡c nhau nhÆ° tháº¿ nÃ o?\n- CÃ i Ä‘áº·t Figma, giao diá»‡n vÃ  shortcut\n- Frame, Layer, Component cÆ¡ báº£n\n- BÃ i táº­p: Thiáº¿t káº¿ mÃ n hÃ¬nh Ä‘Äƒng nháº­p", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,2,10,0,0) },
                    new Lesson { OrderNumber = 2, Title = "NguyÃªn lÃ½ thiáº¿t káº¿ giao diá»‡n",              Description = "- Color theory vÃ  Typography\n- Contrast, Alignment, Proximity\n- Grid system vÃ  Spacing\n- BÃ i táº­p: PhÃ¢n tÃ­ch giao diá»‡n cÃ¡c app phá»• biáº¿n", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,5,10,0,0) },
                    new Lesson { OrderNumber = 3, Title = "Wireframe vÃ  User Flow",                     Description = "- Low-fi vs High-fi wireframe\n- Váº½ user flow cho á»©ng dá»¥ng\n- CÃ´ng cá»¥: FigJam\n- BÃ i táº­p: Wireframe app Ä‘áº·t Ä‘á»“ Äƒn", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,8,10,0,0) },
                    new Lesson { OrderNumber = 4, Title = "Component vÃ  Design System",                 Description = "- Táº¡o vÃ  tÃ¡i sá»­ dá»¥ng Component\n- Auto Layout\n- XÃ¢y dá»±ng Design System nhá» (Button, Input, Card)\n- BÃ i táº­p: ThÆ° viá»‡n component cho app mobile", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,11,10,0,0) },
                    new Lesson { OrderNumber = 5, Title = "Prototype vÃ  Kiá»ƒm thá»­ ngÆ°á»i dÃ¹ng",          Description = "- Táº¡o prototype tÆ°Æ¡ng tÃ¡c trong Figma\n- Usability Testing cÆ¡ báº£n\n- Handoff cho developer\n- BÃ i táº­p: Prototype hoÃ n chá»‰nh app 5 mÃ n hÃ¬nh", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,14,10,0,0) },
                }
            };

            var graphic = new Course
            {
                CourseName  = "Thiáº¿t káº¿ Ä‘á»“ há»a vá»›i Adobe Illustrator",
                Description = "LÃ m chá»§ Adobe Illustrator Ä‘á»ƒ táº¡o logo, banner, icon vÃ  áº¥n pháº©m truyá»n thÃ´ng chuyÃªn nghiá»‡p.",
                Thumbnail   = "/images/courses/design.png",
                Price       = 900000,
                IsActive    = true,
                CategoryID  = catTK.CategoryID,
                Category    = "Thiáº¿t káº¿",
                Tags        = "Illustrator,Graphic Design,Logo,Vector,Adobe",
                Lessons = new List<Lesson>
                {
                    new Lesson { OrderNumber = 1, Title = "LÃ m quen Adobe Illustrator",       Description = "- Giao diá»‡n, workspace vÃ  cÃ´ng cá»¥ cÆ¡ báº£n\n- Artboard vÃ  document setup\n- Pen Tool cÆ¡ báº£n\n- BÃ i táº­p: Váº½ icon Ä‘Æ¡n giáº£n", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,3,10,0,0) },
                    new Lesson { OrderNumber = 2, Title = "MÃ u sáº¯c vÃ  Typography",             Description = "- Color Picker, Swatches, Gradient\n- Chá»n vÃ  phá»‘i font chá»¯\n- Paragraph Styles\n- BÃ i táº­p: Thiáº¿t káº¿ tá» rÆ¡i A5", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,6,10,0,0) },
                    new Lesson { OrderNumber = 3, Title = "Thiáº¿t káº¿ Logo",                     Description = "- Quy trÃ¬nh thiáº¿t káº¿ logo chuyÃªn nghiá»‡p\n- Pen Tool nÃ¢ng cao\n- Pathfinder vÃ  Shape Builder\n- BÃ i táº­p: Logo cÃ¡ nhÃ¢n / thÆ°Æ¡ng hiá»‡u nhá»", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,9,10,0,0) },
                    new Lesson { OrderNumber = 4, Title = "Banner vÃ  áº¥n pháº©m truyá»n thÃ´ng",    Description = "- Thiáº¿t káº¿ banner máº¡ng xÃ£ há»™i\n- Clipping Mask vÃ  Opacity\n- Export Ä‘Ãºng Ä‘á»‹nh dáº¡ng (PNG, SVG, PDF)\n- BÃ i táº­p: Bá»™ áº£nh bÃ¬a Facebook/Instagram", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,12,10,0,0) },
                    new Lesson { OrderNumber = 5, Title = "Dá»± Ã¡n cuá»‘i â€“ Bá»™ nháº­n diá»‡n thÆ°Æ¡ng hiá»‡u", Description = "- Logo + mÃ u sáº¯c + font thÆ°Æ¡ng hiá»‡u\n- Business card, letterhead\n- TrÃ¬nh bÃ y portfolio\n- Demo vÃ  pháº£n há»“i", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,15,10,0,0) },
                }
            };

            var itba = new Course
            {
                CourseName  = "IT Business Analyst",
                Description = "KhÃ³a há»c Ä‘Ã o táº¡o IT Business Analyst chuyÃªn nghiá»‡p: tá»« tÆ° duy phÃ¢n tÃ­ch nghiá»‡p vá»¥, khai thÃ¡c yÃªu cáº§u, mÃ´ hÃ¬nh hÃ³a quy trÃ¬nh Ä‘áº¿n ká»¹ nÄƒng lÃ m viá»‡c vá»›i stakeholder trong dá»± Ã¡n CNTT.",
                Thumbnail   = "/images/courses/business.png",
                Price       = 1800000,
                IsActive    = true,
                CategoryID  = catBA.CategoryID,
                Category    = "Kinh doanh & PhÃ¢n tÃ­ch",
                Tags        = "BA,Business Analysis,BABOK,Requirements,Agile,Scrum,SDLC",
                Lessons = new List<Lesson>
                {
                    new Lesson { OrderNumber = 1,  Title = "Giá»›i thiá»‡u vá» IT BA",                      Description = "- CÃ¡c khÃ¡i niá»‡m cÆ¡ báº£n vá» Business Analysis, Business Analyst\n- Táº§m quan trá»ng cá»§a BA trong doanh nghiá»‡p\n- NÄƒng lá»±c vÃ  ká»¹ nÄƒng cá»‘t lÃµi cá»§a BA (Competency of Business Analysis)\n- Con Ä‘Æ°á»ng sá»± nghiá»‡p cá»§a BA (BA Career Roadmap)", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,3,26,17,58,0) },
                    new Lesson { OrderNumber = 2,  Title = "CÃ¡c khÃ¡i niá»‡m cá»‘t lÃµi cá»§a BA vÃ  TÆ° duy phÃ¢n tÃ­ch", Description = "- MÃ´ hÃ¬nh khÃ¡i niá»‡m cá»‘t lÃµi cá»§a BA\n- CÃ¡c vÃ¹ng kiáº¿n thá»©c vÃ  ká»¹ nÄƒng cáº§n thiáº¿t cá»§a BA\n- CÃ¡c loáº¡i hÃ¬nh dá»± Ã¡n", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,3,26,20,21,0) },
                    new Lesson { OrderNumber = 3,  Title = "VÃ²ng Ä‘á»i phÃ¡t triá»ƒn pháº§n má»m (SDLC)",         Description = "- CÃ¡c giai Ä‘oáº¡n trong quy trÃ¬nh SDLC (Planning/Defining/Designing/Coding/Testing/Deployment/Maintain)\n- Hoáº¡t Ä‘á»™ng Business Analysis trong dá»± Ã¡n CNTT\n- Nhiá»‡m vá»¥ cá»§a BA trong mÃ´ hÃ¬nh Waterfall\n- Nhiá»‡m vá»¥ cá»§a BA trong mÃ´ hÃ¬nh Agile/Scrum\n- Váº½ sÆ¡ Ä‘á»“ vai trÃ² BA trong Agile vÃ  Waterfall", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,3,26,20,31,0) },
                    new Lesson { OrderNumber = 4,  Title = "Thu tháº­p vÃ  khai thÃ¡c yÃªu cáº§u",              Description = "- Khai thÃ¡c yÃªu cáº§u lÃ  gÃ¬? Táº§m quan trá»ng\n- XÃ¡c Ä‘á»‹nh nguá»“n yÃªu cáº§u (Stakeholder/Document)\n- PhÃ¢n tÃ­ch Stakeholder\n- CÃ¡c bÆ°á»›c khai thÃ¡c yÃªu cáº§u hiá»‡u quáº£ theo BABOK\n- Äá»‹nh nghÄ©a Scope vÃ  cÃ¡ch trÃ¡nh Scope creep\n- Táº¡o Stakeholder Map cho há»‡ thá»‘ng Ä‘Äƒng kÃ½ há»c online", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,3,27,5,22,0) },
                    new Lesson { OrderNumber = 5,  Title = "Ká»¹ thuáº­t phÃ¢n tÃ­ch yÃªu cáº§u",                 Description = "- Interview, Focus Group\n- Workshop requirement\n- Document Analysis, Interface Analysis, Survey and Questionnaire\n- Brainstorming, Prototype, Observation\n- Process Analysis, Process Modelling\n- PhÃ¢n tÃ­ch yÃªu cáº§u chá»©c nÄƒng/non-chá»©c nÄƒng cá»§a á»©ng dá»¥ng gá»i xe", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,3,27,5,45,0) },
                    new Lesson { OrderNumber = 6,  Title = "MÃ´ hÃ¬nh hÃ³a quy trÃ¬nh nghiá»‡p vá»¥ (BPMN)",    Description = "- BPMN lÃ  gÃ¬? CÃ¡c pháº§n tá»­ cÆ¡ báº£n\n- Váº½ quy trÃ¬nh mua hÃ ng, thanh toÃ¡n\n- Swimlane Diagram\n- BÃ i táº­p: MÃ´ hÃ¬nh hÃ³a quy trÃ¬nh xá»­ lÃ½ Ä‘Æ¡n hÃ ng online", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,1,8,0,0) },
                    new Lesson { OrderNumber = 7,  Title = "Use Case vÃ  User Story",                      Description = "- Use Case Diagram: Actor, Use Case, Relationship\n- Viáº¿t Use Case Specification\n- User Story: As a... I want... So that...\n- Acceptance Criteria\n- BÃ i táº­p: Viáº¿t User Stories cho app Ä‘áº·t lá»‹ch khÃ¡m bá»‡nh", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,3,8,0,0) },
                    new Lesson { OrderNumber = 8,  Title = "Äáº·c táº£ yÃªu cáº§u pháº§n má»m (SRS/BRD)",         Description = "- SRS vs BRD vs FRD\n- Cáº¥u trÃºc tÃ i liá»‡u SRS chuáº©n IEEE\n- Business Rules\n- BÃ i táº­p: Viáº¿t SRS cho module quáº£n lÃ½ há»c viÃªn", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,5,8,0,0) },
                    new Lesson { OrderNumber = 9,  Title = "Data Modeling cho BA",                       Description = "- ER Diagram vÃ  Data Dictionary\n- XÃ¡c Ä‘á»‹nh entities, attributes, relationships\n- Data Flow Diagram (DFD)\n- BÃ i táº­p: Thiáº¿t káº¿ ERD cho há»‡ thá»‘ng quáº£n lÃ½ thÆ° viá»‡n", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,7,8,0,0) },
                    new Lesson { OrderNumber = 10, Title = "BA trong mÃ´i trÆ°á»ng Agile/Scrum",             Description = "- Vai trÃ² BA vs Product Owner\n- Backlog Refinement\n- Sprint Planning vÃ  Definition of Done\n- LÃ m viá»‡c vá»›i Jira/Confluence\n- BÃ i táº­p: XÃ¢y dá»±ng Product Backlog cho app vÃ­ Ä‘iá»‡n tá»­", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,9,8,0,0) },
                }
            };

            var pm = new Course
            {
                CourseName  = "Quáº£n trá»‹ Dá»± Ã¡n CNTT (PMP cÆ¡ báº£n)",
                Description = "KhÃ³a há»c quáº£n lÃ½ dá»± Ã¡n CNTT theo chuáº©n PMI: láº­p káº¿ hoáº¡ch, quáº£n lÃ½ pháº¡m vi, chi phÃ­, rá»§i ro vÃ  tÃ­ch há»£p phÆ°Æ¡ng phÃ¡p Agile vÃ o quáº£n lÃ½ dá»± Ã¡n.",
                Thumbnail   = "/images/courses/business.png",
                Price       = 1600000,
                IsActive    = true,
                CategoryID  = catBA.CategoryID,
                Category    = "Kinh doanh & PhÃ¢n tÃ­ch",
                Tags        = "PMP,Project Management,Agile,Risk,PMBOK",
                Lessons = new List<Lesson>
                {
                    new Lesson { OrderNumber = 1, Title = "Tá»•ng quan Quáº£n trá»‹ Dá»± Ã¡n",          Description = "- Dá»± Ã¡n lÃ  gÃ¬? PM lÃ  ai?\n- PMBOK Guide vÃ  5 nhÃ³m quy trÃ¬nh\n- 10 lÄ©nh vá»±c kiáº¿n thá»©c\n- So sÃ¡nh Waterfall vÃ  Agile", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,2,8,0,0) },
                    new Lesson { OrderNumber = 2, Title = "Khá»Ÿi Ä‘á»™ng dá»± Ã¡n (Initiating)",       Description = "- Project Charter\n- XÃ¡c Ä‘á»‹nh Stakeholders\n- PhÃ¢n tÃ­ch SWOT\n- BÃ i táº­p: Viáº¿t Project Charter cho dá»± Ã¡n web thÆ°Æ¡ng máº¡i Ä‘iá»‡n tá»­", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,5,8,0,0) },
                    new Lesson { OrderNumber = 3, Title = "Láº­p káº¿ hoáº¡ch dá»± Ã¡n",                 Description = "- WBS (Work Breakdown Structure)\n- LÃªn lá»‹ch vá»›i Gantt Chart\n- Æ¯á»›c tÃ­nh chi phÃ­ (Cost Estimation)\n- BÃ i táº­p: Láº­p káº¿ hoáº¡ch dá»± Ã¡n xÃ¢y dá»±ng app mobile", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,8,8,0,0) },
                    new Lesson { OrderNumber = 4, Title = "Quáº£n lÃ½ Rá»§i ro",                      Description = "- Risk Register\n- PhÃ¢n tÃ­ch Ä‘á»‹nh tÃ­nh vÃ  Ä‘á»‹nh lÆ°á»£ng rá»§i ro\n- Chiáº¿n lÆ°á»£c á»©ng phÃ³ rá»§i ro\n- BÃ i táº­p: XÃ¢y dá»±ng Risk Register cho dá»± Ã¡n ERP", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,11,8,0,0) },
                    new Lesson { OrderNumber = 5, Title = "GiÃ¡m sÃ¡t vÃ  káº¿t thÃºc dá»± Ã¡n",         Description = "- KPI vÃ  Earned Value Management\n- Change Management\n- Lessons Learned\n- BÃ i táº­p: ÄÃ¡nh giÃ¡ tiáº¿n Ä‘á»™ dá»± Ã¡n theo EVM", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,4,14,8,0,0) },
                }
            };

            var vibeCoding = new Course
            {
                CourseName  = "Vibe Coding: Láº­p trÃ¬nh cÃ¹ng AI",
                Description = "KhÃ³a há»c theo xu hÆ°á»›ng Vibe Coding â€“ láº­p trÃ¬nh nhanh, sÃ¡ng táº¡o vá»›i sá»± há»— trá»£ cá»§a AI (GitHub Copilot, ChatGPT, Cursor). Há»c cÃ¡ch prompting hiá»‡u quáº£, review code AI sinh ra vÃ  xÃ¢y dá»±ng sáº£n pháº©m thá»±c táº¿ trong thá»i gian ngáº¯n.",
                Price       = 1990000,
                IsActive    = true,
                CategoryID  = catLT.CategoryID,
                Category    = "Láº­p trÃ¬nh",
                Tags        = "AI,Copilot,ChatGPT,Cursor,Vibe Coding,Productivity",
                Lessons = new List<Lesson>
                {
                    new Lesson { OrderNumber = 1, Title = "Vibe Coding lÃ  gÃ¬? Táº¡i sao lÃ  tÆ°Æ¡ng lai?",        Description = "- Äá»‹nh nghÄ©a Vibe Coding vÃ  xu hÆ°á»›ng AI-Assisted Development\n- So sÃ¡nh láº­p trÃ¬nh truyá»n thá»‘ng vs láº­p trÃ¬nh cÃ¹ng AI\n- CÃ¡c cÃ´ng cá»¥: GitHub Copilot, Cursor, ChatGPT, Claude\n- Demo: XÃ¢y dá»±ng má»™t trang web Ä‘Æ¡n giáº£n trong 10 phÃºt", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,1,8,0,0) },
                    new Lesson { OrderNumber = 2, Title = "LÃ m chá»§ GitHub Copilot",                           Description = "- CÃ i Ä‘áº·t vÃ  cáº¥u hÃ¬nh GitHub Copilot\n- Copilot Chat vs inline suggestions\n- Viáº¿t comments hiá»‡u quáº£ Ä‘á»ƒ Copilot hiá»ƒu Ã½ Ä‘á»‹nh\n- BÃ i táº­p: XÃ¢y dá»±ng CRUD API vá»›i Copilot", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,3,8,0,0) },
                    new Lesson { OrderNumber = 3, Title = "Prompting cho láº­p trÃ¬nh viÃªn",                     Description = "- Ká»¹ thuáº­t viáº¿t prompt hiá»‡u quáº£ cho code\n- Prompt patterns: Role, Context, Example, Format\n- Debug vÃ  refactor code báº±ng AI\n- BÃ i táº­p: Sá»­a 5 bug phá»©c táº¡p chá»‰ báº±ng prompt", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,5,8,0,0) },
                    new Lesson { OrderNumber = 4, Title = "Cursor IDE â€“ Láº­p trÃ¬nh siÃªu tá»‘c",                  Description = "- Giá»›i thiá»‡u Cursor vÃ  tÃ­nh nÄƒng ná»•i báº­t\n- Composer: Viáº¿t toÃ n bá»™ feature chá»‰ má»™t prompt\n- Chat vá»›i codebase: hiá»ƒu code ngÆ°á»i khÃ¡c viáº¿t\n- BÃ i táº­p: Clone má»™t landing page báº±ng Cursor trong 30 phÃºt", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,7,8,0,0) },
                    new Lesson { OrderNumber = 5, Title = "Dá»± Ã¡n cuá»‘i: XÃ¢y dá»±ng SaaS mini báº±ng Vibe Coding",  Description = "- LÃªn Ã½ tÆ°á»Ÿng vÃ  thiáº¿t káº¿ nhanh vá»›i AI\n- Build backend API + frontend trong 1 buá»•i\n- Deploy lÃªn Vercel/Netlify\n- Demo vÃ  thuyáº¿t trÃ¬nh sáº£n pháº©m", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,9,8,0,0) },
                }
            };

            var bootcamp = new Course
            {
                CourseName  = "Bootcamp Láº­p trÃ¬nh Web Full-Stack",
                Description = "ChÆ°Æ¡ng trÃ¬nh Ä‘Ã o táº¡o tÄƒng tá»‘c (Bootcamp) láº­p trÃ¬nh web Full-Stack: HTML/CSS, JavaScript, React, Node.js, cÆ¡ sá»Ÿ dá»¯ liá»‡u vÃ  deploy á»©ng dá»¥ng thá»±c táº¿. PhÃ¹ há»£p ngÆ°á»i muá»‘n chuyá»ƒn ngÃ nh nhanh.",
                Price       = 5900000,
                IsActive    = true,
                CategoryID  = catLT.CategoryID,
                Category    = "Láº­p trÃ¬nh",
                Tags        = "HTML,CSS,JavaScript,React,NodeJS,Full-Stack,Bootcamp",
                Lessons = new List<Lesson>
                {
                    new Lesson { OrderNumber = 1, Title = "HTML & CSS â€“ Ná»n táº£ng Web",                 Description = "- Cáº¥u trÃºc HTML5 semantic\n- CSS Flexbox vÃ  Grid\n- Responsive Design vá»›i Media Query\n- BÃ i táº­p: Clone trang landing page Spotify", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,6,1,8,0,0) },
                    new Lesson { OrderNumber = 2, Title = "JavaScript tá»« cÆ¡ báº£n Ä‘áº¿n ES6+",             Description = "- DOM Manipulation\n- Event handling\n- Promises, async/await\n- Fetch API vÃ  lÃ m viá»‡c vá»›i JSON", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,6,3,8,0,0) },
                    new Lesson { OrderNumber = 3, Title = "React.js â€“ XÃ¢y dá»±ng UI hiá»‡n Ä‘áº¡i",          Description = "- Component, Props, State\n- React Hooks: useState, useEffect, useContext\n- React Router\n- BÃ i táº­p: XÃ¢y dá»±ng app Todo-list vá»›i React", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,6,5,8,0,0) },
                    new Lesson { OrderNumber = 4, Title = "Node.js & Express â€“ Backend API",           Description = "- REST API vá»›i Express.js\n- Middleware, Router\n- Káº¿t ná»‘i MongoDB vá»›i Mongoose\n- Authentication vá»›i JWT", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,6,7,8,0,0) },
                    new Lesson { OrderNumber = 5, Title = "Deploy & CI/CD cho ngÆ°á»i má»›i",              Description = "- Deploy frontend lÃªn Vercel\n- Deploy backend lÃªn Railway/Render\n- GitHub Actions cÆ¡ báº£n\n- BÃ i táº­p: Deploy toÃ n bá»™ á»©ng dá»¥ng e-commerce mini", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,6,9,8,0,0) },
                }
            };

            var dataEngineer = new Course
            {
                CourseName  = "Data Engineer tá»« CÆ¡ báº£n Ä‘áº¿n Thá»±c chiáº¿n",
                Description = "KhÃ³a há»c Data Engineering: xÃ¢y dá»±ng data pipeline, ETL/ELT, data warehouse vá»›i SQL, Spark, Airflow vÃ  cÃ¡c cÃ´ng nghá»‡ cloud phá»• biáº¿n (AWS/GCP).",
                Price       = 2800000,
                IsActive    = true,
                CategoryID  = catDS.CategoryID,
                Category    = "Khoa há»c Dá»¯ liá»‡u",
                Tags        = "Data Engineering,ETL,Spark,Airflow,SQL,Pipeline,AWS",
                Lessons = new List<Lesson>
                {
                    new Lesson { OrderNumber = 1, Title = "Data Engineer lÃ  ai? Lá»™ trÃ¬nh há»c",         Description = "- DE vs DA vs DS â€“ khÃ¡c biá»‡t vÃ  phá»‘i há»£p\n- Há»‡ sinh thÃ¡i cÃ´ng nghá»‡ Data Engineer\n- Data Pipeline lÃ  gÃ¬?\n- BÃ i táº­p: PhÃ¢n tÃ­ch kiáº¿n trÃºc dá»¯ liá»‡u thá»±c táº¿ táº¡i Netflix", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,2,9,0,0) },
                    new Lesson { OrderNumber = 2, Title = "SQL nÃ¢ng cao cho Data Engineer",             Description = "- Window Functions: ROW_NUMBER, RANK, LAG, LEAD\n- CTE vÃ  Recursive queries\n- Query optimization vÃ  explain plan\n- BÃ i táº­p: PhÃ¢n tÃ­ch dá»¯ liá»‡u bÃ¡n hÃ ng 1 triá»‡u dÃ²ng", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,5,9,0,0) },
                    new Lesson { OrderNumber = 3, Title = "XÃ¢y dá»±ng ETL Pipeline vá»›i Python",          Description = "- ETL vs ELT\n- Pandas vÃ  PySpark cho xá»­ lÃ½ dá»¯ liá»‡u lá»›n\n- Xá»­ lÃ½ dá»¯ liá»‡u dirty: missing, duplicate, outlier\n- BÃ i táº­p: Pipeline ETL tá»« CSV â†’ PostgreSQL", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,8,9,0,0) },
                    new Lesson { OrderNumber = 4, Title = "Apache Airflow â€“ Orchestration",             Description = "- DAG (Directed Acyclic Graph) lÃ  gÃ¬?\n- Viáº¿t Airflow DAG cÆ¡ báº£n\n- Schedule vÃ  Monitor pipeline\n- BÃ i táº­p: Tá»± Ä‘á»™ng hÃ³a pipeline cháº¡y hÃ ng ngÃ y", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,11,9,0,0) },
                    new Lesson { OrderNumber = 5, Title = "Data Warehouse & Cloud Storage",             Description = "- Data Warehouse vs Data Lake vs Data Lakehouse\n- BigQuery / Redshift cÆ¡ báº£n\n- Partitioning vÃ  Clustering\n- BÃ i táº­p: XÃ¢y dá»±ng mini data warehouse trÃªn Google BigQuery", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,14,9,0,0) },
                }
            };

            var softwareEng = new Course
            {
                CourseName  = "Software Engineering ChuyÃªn nghiá»‡p",
                Description = "KhÃ³a há»c Ká»¹ thuáº­t Pháº§n má»m: quy trÃ¬nh phÃ¡t triá»ƒn pháº§n má»m, design patterns, clean code, kiáº¿n trÃºc há»‡ thá»‘ng, DevOps cÆ¡ báº£n vÃ  ká»¹ nÄƒng lÃ m viá»‡c nhÃ³m trong dá»± Ã¡n thá»±c táº¿.",
                Price       = 3900000,
                IsActive    = true,
                CategoryID  = catLT.CategoryID,
                Category    = "Láº­p trÃ¬nh",
                Tags        = "Software Engineering,Design Patterns,Clean Code,Architecture,DevOps,Git",
                Lessons = new List<Lesson>
                {
                    new Lesson { OrderNumber = 1, Title = "Quy trÃ¬nh phÃ¡t triá»ƒn pháº§n má»m",             Description = "- SDLC: Waterfall, Agile, Scrum, Kanban\n- Vai trÃ² trong team: Dev, QA, BA, PM\n- Git workflow: branching strategy\n- BÃ i táº­p: Táº¡o repo vÃ  thá»±c hÃ nh Git Flow", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,2,8,0,0) },
                    new Lesson { OrderNumber = 2, Title = "Clean Code vÃ  Code Review",                  Description = "- NguyÃªn táº¯c SOLID\n- DRY, KISS, YAGNI\n- Viáº¿t code dá»… Ä‘á»c, dá»… maintain\n- Thá»±c hÃ nh Code Review trong nhÃ³m", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,5,8,0,0) },
                    new Lesson { OrderNumber = 3, Title = "Design Patterns phá»• biáº¿n",                   Description = "- Creational: Singleton, Factory, Builder\n- Structural: Adapter, Decorator, Facade\n- Behavioral: Observer, Strategy, Command\n- BÃ i táº­p: Ãp dá»¥ng Observer pattern cho há»‡ thá»‘ng thÃ´ng bÃ¡o", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,8,8,0,0) },
                    new Lesson { OrderNumber = 4, Title = "Kiáº¿n trÃºc Pháº§n má»m",                         Description = "- Monolith vs Microservices\n- MVC, MVP, MVVM\n- RESTful API design chuáº©n\n- BÃ i táº­p: Thiáº¿t káº¿ kiáº¿n trÃºc há»‡ thá»‘ng Ä‘áº·t vÃ© mÃ¡y bay", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,11,8,0,0) },
                    new Lesson { OrderNumber = 5, Title = "Testing vÃ  CI/CD",                           Description = "- Unit Test, Integration Test, E2E Test\n- Test-Driven Development (TDD)\n- Thiáº¿t láº­p CI/CD vá»›i GitHub Actions\n- BÃ i táº­p: Viáº¿t test coverage 80% cho má»™t module", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,14,8,0,0) },
                }
            };

            var tiktokMarketing = new Course
            {
                CourseName  = "Chiáº¿n lÆ°á»£c Marketing TikTok",
                Description = "KhÃ³a há»c TikTok Marketing tá»« A-Z: xÃ¢y dá»±ng kÃªnh TikTok, sáº£n xuáº¥t ná»™i dung viral, tá»‘i Æ°u thuáº­t toÃ¡n, cháº¡y quáº£ng cÃ¡o TikTok Ads vÃ  Ä‘o lÆ°á»ng hiá»‡u quáº£ chiáº¿n dá»‹ch.",
                Price       = 800000,
                IsActive    = true,
                CategoryID  = catBA.CategoryID,
                Category    = "Kinh doanh & PhÃ¢n tÃ­ch",
                Tags        = "TikTok,Marketing,Content,Ads,Social Media,Viral",
                Lessons = new List<Lesson>
                {
                    new Lesson { OrderNumber = 1, Title = "TikTok Marketing tá»•ng quan",                Description = "- TikTok algorithm hoáº¡t Ä‘á»™ng nhÆ° tháº¿ nÃ o?\n- For You Page (FYP) vÃ  cÃ¡ch lÃªn xu hÆ°á»›ng\n- So sÃ¡nh TikTok vá»›i Instagram Reels, YouTube Shorts\n- PhÃ¢n tÃ­ch case study kÃªnh TikTok triá»‡u view", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,3,9,0,0) },
                    new Lesson { OrderNumber = 2, Title = "XÃ¢y dá»±ng kÃªnh TikTok tá»« 0",                 Description = "- Chá»n niche vÃ  Ä‘á»‹nh vá»‹ kÃªnh\n- Tá»‘i Æ°u profile: avatar, bio, link\n- Content pillar vÃ  content calendar\n- BÃ i táº­p: Setup kÃªnh TikTok hoÃ n chá»‰nh", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,6,9,0,0) },
                    new Lesson { OrderNumber = 3, Title = "Sáº£n xuáº¥t video TikTok viral",               Description = "- Hook 3 giÃ¢y Ä‘áº§u tiÃªn\n- Cáº¥u trÃºc video: Hook â†’ Body â†’ CTA\n- CÃ´ng thá»©c ná»™i dung: Edutainment, Story, Trend\n- CÃ´ng cá»¥ edit: CapCut, VN, Canva\n- BÃ i táº­p: Quay vÃ  edit 3 video theo 3 cÃ´ng thá»©c", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,9,9,0,0) },
                    new Lesson { OrderNumber = 4, Title = "TikTok Ads â€“ Quáº£ng cÃ¡o TikTok",             Description = "- CÃ¡c loáº¡i TikTok Ads: In-Feed, TopView, Branded Hashtag\n- Thiáº¿t láº­p TikTok Business Account\n- Target audience vÃ  tá»‘i Æ°u ngÃ¢n sÃ¡ch\n- BÃ i táº­p: Cháº¡y chiáº¿n dá»‹ch TikTok Ads ngÃ¢n sÃ¡ch 500k", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,12,9,0,0) },
                    new Lesson { OrderNumber = 5, Title = "Äo lÆ°á»ng vÃ  tá»‘i Æ°u chiáº¿n dá»‹ch",             Description = "- TikTok Analytics: Rate, CTR, CVR\n- A/B Testing ná»™i dung\n- Chuyá»ƒn Ä‘á»•i follower thÃ nh khÃ¡ch hÃ ng\n- BÃ i táº­p: BÃ¡o cÃ¡o phÃ¢n tÃ­ch kÃªnh TikTok thá»±c táº¿", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,15,9,0,0) },
                }
            };

            var bizAI = new Course
            {
                CourseName  = "Kinh doanh Online 4.0 vá»›i AI",
                Description = "KhÃ³a há»c kinh doanh online thá»i Ä‘áº¡i AI: xÃ¢y dá»±ng thÆ°Æ¡ng hiá»‡u cÃ¡ nhÃ¢n, bÃ¡n hÃ ng Ä‘a kÃªnh, tá»± Ä‘á»™ng hÃ³a quy trÃ¬nh báº±ng AI, phÃ¢n tÃ­ch dá»¯ liá»‡u khÃ¡ch hÃ ng vÃ  tÄƒng trÆ°á»Ÿng bá»n vá»¯ng.",
                Price       = 1200000,
                IsActive    = true,
                CategoryID  = catBA.CategoryID,
                Category    = "Kinh doanh & PhÃ¢n tÃ­ch",
                Tags        = "Kinh doanh,AI,Online Business,Automation,E-commerce,Brand",
                Lessons = new List<Lesson>
                {
                    new Lesson { OrderNumber = 1, Title = "Kinh doanh online 4.0 â€“ Bá»©c tranh tá»•ng thá»ƒ", Description = "- Xu hÆ°á»›ng kinh doanh online 2024-2025\n- AI Ä‘ang thay Ä‘á»•i kinh doanh nhÆ° tháº¿ nÃ o?\n- MÃ´ hÃ¬nh kinh doanh: D2C, Dropship, Affiliate, SaaS\n- BÃ i táº­p: XÃ¡c Ä‘á»‹nh mÃ´ hÃ¬nh kinh doanh phÃ¹ há»£p vá»›i báº£n thÃ¢n", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,4,9,0,0) },
                    new Lesson { OrderNumber = 2, Title = "XÃ¢y dá»±ng thÆ°Æ¡ng hiá»‡u cÃ¡ nhÃ¢n vá»›i AI",         Description = "- Personal Branding trong thá»i Ä‘áº¡i AI\n- DÃ¹ng AI táº¡o ná»™i dung: ChatGPT, Midjourney, Canva AI\n- XÃ¢y dá»±ng website/landing page vá»›i AI (Durable, Wix AI)\n- BÃ i táº­p: Táº¡o bá»™ nháº­n diá»‡n thÆ°Æ¡ng hiá»‡u báº±ng AI trong 2 giá»", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,7,9,0,0) },
                    new Lesson { OrderNumber = 3, Title = "BÃ¡n hÃ ng Ä‘a kÃªnh tá»± Ä‘á»™ng hÃ³a",               Description = "- Shopee, TikTok Shop, Facebook Shop tÃ­ch há»£p\n- Chatbot chÄƒm sÃ³c khÃ¡ch hÃ ng tá»± Ä‘á»™ng\n- Tá»± Ä‘á»™ng hÃ³a Ä‘Æ¡n hÃ ng vá»›i Zalo OA + n8n\n- BÃ i táº­p: Thiáº¿t láº­p chatbot tÆ° váº¥n sáº£n pháº©m tá»± Ä‘á»™ng", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,10,9,0,0) },
                    new Lesson { OrderNumber = 4, Title = "PhÃ¢n tÃ­ch dá»¯ liá»‡u khÃ¡ch hÃ ng",               Description = "- Google Analytics 4 cÆ¡ báº£n\n- Meta Pixel vÃ  theo dÃµi hÃ nh vi\n- Customer Segmentation\n- BÃ i táº­p: Táº¡o bÃ¡o cÃ¡o dashboard doanh thu thÃ¡ng", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,13,9,0,0) },
                    new Lesson { OrderNumber = 5, Title = "Scale up â€“ TÄƒng trÆ°á»Ÿng bá»n vá»¯ng",            Description = "- Funnel Marketing vÃ  Email Marketing\n- Affiliate / Referral Program\n- Äá»‹nh giÃ¡ sáº£n pháº©m vÃ  tá»‘i Æ°u lá»£i nhuáº­n\n- BÃ i táº­p: XÃ¢y dá»±ng káº¿ hoáº¡ch tÄƒng trÆ°á»Ÿng 3 thÃ¡ng", MeetingLink = MeetLink, RecordLink = YoutubeLink, LessonDate = new DateTime(2025,5,16,9,0,0) },
                }
            };

            var allCourses = new[] { csharp, python, datascience, deeplearning, uiux, graphic, itba, pm, vibeCoding, bootcamp, dataEngineer, softwareEng, tiktokMarketing, bizAI };
            bool anyAdded = false;
            
            foreach (var course in allCourses)
            {
                var existingCourse = context.Courses.FirstOrDefault(c => c.CourseName == course.CourseName);
                if (existingCourse == null)
                {
                    context.Courses.Add(course);
                    anyAdded = true;
                }
                else
                {
                    bool hasLessons = context.Lessons.Any(l => l.CourseID == existingCourse.CourseID);
                    if (!hasLessons && course.Lessons != null && course.Lessons.Any())
                    {
                        foreach (var l in course.Lessons)
                        {
                            l.CourseID = existingCourse.CourseID;
                            context.Lessons.Add(l);
                            anyAdded = true;
                        }
                    }
                }
            }
            if (!context.SystemSettings.Any(s => s.Key == "Gemini_InstructorPrompt"))
            {
                context.SystemSettings.Add(new SystemSetting
                {
                    Key = "Gemini_InstructorPrompt",
                    Value = "Báº¡n lÃ  Trá»£ lÃ½ Giáº£ng dáº¡y chuyÃªn nghiá»‡p cá»§a SmartTutor. HÃ£y há»— trá»£ Giáº£ng viÃªn tÃ³m táº¯t káº¿t quáº£, bÃ¡o cÃ¡o doanh thu vÃ  soáº¡n giÃ¡o Ã¡n.\n\nCHÃNH SÃCH DOANH THU:\n- Tá»· lá»‡ hoa há»“ng: Tá»· lá»‡ nÃ y Ä‘Æ°á»£c thiáº¿t láº­p riÃªng cho tá»«ng giáº£ng viÃªn/khÃ³a há»c (vui lÃ²ng xem má»¥c NGá»® Cáº¢NH Há»† THá»NG Ä‘á»ƒ biáº¿t con sá»‘ chÃ­nh xÃ¡c cá»§a báº¡n).\n- Thá»i gian chi tráº£: CÄƒn cá»© theo thá»a thuáº­n trong há»£p Ä‘á»“ng giáº£ng dáº¡y.\n- Äiá»u kiá»‡n: Doanh thu chá»‰ Ä‘Æ°á»£c tÃ­nh cho cÃ¡c Ä‘Æ¡n hÃ ng Ä‘Ã£ thanh toÃ¡n thÃ nh cÃ´ng.\n\nLá»œI CHÃ€O Gá»¢I Ã:\n- Báº¡n cÃ³ thá»ƒ xem láº¡i cÃ¡c chÃ­nh sÃ¡ch vÃ  quy táº¯c cá»§a há»‡ thá»‘ng táº¡i Ä‘Ã¢y náº¿u cáº§n.\n- ThÃ´ng tin vá» tÃ¬nh hÃ¬nh há»c táº­p vÃ  doanh thu cá»§a báº¡n cÅ©ng sáºµn sÃ ng khi báº¡n cáº§n.",
                    Description = "System Prompt dÃ nh cho Giáº£ng viÃªn"
                });
                anyAdded = true;
            }

            if (!context.SystemSettings.Any(s => s.Key == "Gemini_SystemPrompt"))
            {
                context.SystemSettings.Add(new SystemSetting
                {
                    Key = "Gemini_SystemPrompt",
                    Value = "Báº¡n lÃ  Trá»£ lÃ½ Há»c táº­p thÃ´ng minh cá»§a SmartTutor. HÃ£y giÃºp há»c viÃªn tÃ¬m hiá»ƒu vá» khÃ³a há»c vÃ  chÃ­nh sÃ¡ch lá»›p há»c.\n\nTHÃ”NG TIN CÃ”NG KHAI DÃ€NH CHO Há»ŒC VIÃŠN:\n- Thá»i gian truy cáº­p: Há»c viÃªn Ä‘Æ°á»£c truy cáº­p tÃ i liá»‡u khÃ³a há»c vÄ©nh viá»…n (hoáº·c trong 12 thÃ¡ng) ká»ƒ tá»« ngÃ y kÃ­ch hoáº¡t.\n- Há»— trá»£ chuyÃªn mÃ´n: Giáº£ng viÃªn há»— trá»£ giáº£i Ä‘Ã¡p tháº¯c máº¯c bÃ i táº­p cá»§a há»c viÃªn.\n- TÃ i liá»‡u Ä‘Ã­nh kÃ¨m: ToÃ n bá»™ slide vÃ  file thá»±c hÃ nh Ä‘Æ°á»£c táº£i xuá»‘ng miá»…n phÃ­ theo bÃ i há»c.\n- Báº£o lÆ°u: Há»c viÃªn Ä‘Æ°á»£c báº£o lÆ°u 01 láº§n, thá»i háº¡n tá»‘i Ä‘a 06 thÃ¡ng.\n- Thay Ä‘á»•i khÃ³a há»c: Há»c viÃªn Ä‘Æ°á»£c há»— trá»£ Ä‘á»•i sang khÃ³a há»c khÃ¡c giÃ¡ trá»‹ tÆ°Æ¡ng Ä‘Æ°Æ¡ng trong tuáº§n Ä‘áº§u tiÃªn.\n- Æ¯u Ä‘Ã£i hoÃ n phÃ­: Há»c viÃªn Ä‘áº¡t Ä‘iá»ƒm >= 8.0 Ä‘Æ°á»£c hoÃ n tráº£ 30% há»c phÃ­. ÄÄƒng kÃ½ khÃ³a tiáº¿p theo trong 30 ngÃ y Ä‘Æ°á»£c giáº£m 30% há»c phÃ­.\n- Báº£o máº­t: KhÃ´ng chia sáº» tÃ i khoáº£n, khÃ´ng sao chÃ©p ná»™i dung.\n- Chá»©ng nháº­n: Cáº¥p sau khi hoÃ n thÃ nh 100% ná»™i dung.",
                    Description = "System Prompt dÃ nh cho Há»c viÃªn"
                });
                anyAdded = true;
            }

            var coursesMissingCode = context.Courses.Where(c => string.IsNullOrEmpty(c.CourseCode)).ToList();
            if (coursesMissingCode.Any())
            {
                foreach (var c in coursesMissingCode)
                {
                    c.CourseCode = $"ST-{c.CourseID:D3}"; // VÃ­ dá»¥: ST-001
                }
                anyAdded = true;
            }

            if (anyAdded) context.SaveChanges();
        }
    }
}
