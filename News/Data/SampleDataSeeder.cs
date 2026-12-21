using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using News.Models;

namespace News.Data
{
    // Sample articles for a fresh development database, so the first run
    // shows a working site instead of an empty home page and a dashboard
    // full of zeroes.
    //
    // Three guards keep this harmless:
    //   1. Program.cs only calls it in Development.
    //   2. It does nothing unless the articles table is completely empty,
    //      so it never touches a database that already has real articles,
    //      and running the site again adds nothing.
    //   3. Without a user to be the author it logs a line and returns,
    //      rather than inventing an account.
    //
    // The articles are illustrative explainers, not reporting. They don't
    // describe real events, real people or real statistics, and their cover
    // images are flat illustrations kept in wwwroot/images/sample.
    public static class SampleDataSeeder
    {
        public static async Task SeedAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var logger = scope.ServiceProvider
                .GetRequiredService<ILoggerFactory>()
                .CreateLogger(nameof(SampleDataSeeder));

            try
            {
                var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

                if (await context.NewsArticles.AnyAsync())
                {
                    return;
                }

                // Prefer the admin that AdminSeeder just created. If no
                // account is configured yet there is nobody to attribute the
                // articles to, so leave the database empty for now; the next
                // run with an admin configured will seed it.
                var author = await context.Users
                    .OrderByDescending(u => u.IsAdmin)
                    .ThenBy(u => u.UserId)
                    .FirstOrDefaultAsync();

                if (author == null)
                {
                    logger.LogInformation(
                        "Sample articles were skipped because there is no user yet. " +
                        "Configure AdminUser (run.bat does this for you) and restart.");
                    return;
                }

                var reader = await GetOrCreateSampleReaderAsync(context, author);
                var articles = BuildArticles(author.UserId);

                context.NewsArticles.AddRange(articles);
                await context.SaveChangesAsync();

                // Comments need real article ids, so they go in second.
                context.Comments.AddRange(BuildComments(articles, reader.UserId));
                await context.SaveChangesAsync();

                logger.LogInformation(
                    "Added {Count} sample articles to the empty development database.",
                    articles.Count);
            }
            catch (Exception ex)
            {
                // Sample content is a convenience. If it fails, the site
                // should still start and say so in the log.
                logger.LogWarning(ex, "Sample article seeding was skipped.");
            }
        }

        // Comments read oddly when the author writes all of them, so they
        // come from a reader. An existing non-admin user is used when there
        // is one. Otherwise this creates a sample reader whose password is
        // random bytes that are hashed and thrown away, so the account
        // exists for attribution only and nobody can sign in with it.
        private static async Task<User> GetOrCreateSampleReaderAsync(
            ApplicationDbContext context, User author)
        {
            var existing = await context.Users
                .Where(u => !u.IsAdmin && u.UserId != author.UserId)
                .OrderBy(u => u.UserId)
                .FirstOrDefaultAsync();

            if (existing != null)
            {
                return existing;
            }

            var reader = new User
            {
                Username = "sample.reader",
                Email = "sample.reader@example.com",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(
                    Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))),
                IsAdmin = false,
                CreatedDate = DateTime.Now
            };

            context.Users.Add(reader);
            await context.SaveChangesAsync();
            return reader;
        }

        private static List<NewsArticle> BuildArticles(int authorId)
        {
            var now = DateTime.Now;

            // Dates are relative to startup, so the home page always looks
            // current and the dashboard's "today's news" card has something
            // in it, whenever someone clones the project.
            return new List<NewsArticle>
            {
                new()
                {
                    Title = "چطور یک رمز عبور خوب انتخاب کنیم و نگهش داریم؟",
                    Category = "Technology",
                    ImageUrl = "/images/sample/technology-security.jpg",
                    AuthorId = authorId,
                    CreatedDate = now.AddMinutes(-40),
                    ViewCount = 128,
                    Content = """
                        بیشتر حساب‌های اینترنتی نه به خاطر حمله‌های پیچیده، بلکه به خاطر رمزهای تکراری و ساده از دست می‌روند. وقتی یک رمز را در چند سایت استفاده می‌کنیم، لو رفتن اطلاعات یکی از آن‌ها کافی است تا بقیه حساب‌ها هم در خطر بیفتند.

                        رمز خوب لزوماً پر از نشانه‌های عجیب نیست. یک عبارت بلند که فقط خودتان می‌دانید، معمولاً هم امن‌تر است و هم راحت‌تر به یاد می‌ماند. مهم‌تر از پیچیدگی، این است که رمز هر حساب با بقیه فرق داشته باشد.

                        برای اینکه مجبور نباشید همه را حفظ کنید، یک مدیر رمز عبور بهترین انتخاب است. این برنامه‌ها برای هر سایت یک رمز تصادفی می‌سازند و همه را در یک صندوق رمزنگاری‌شده نگه می‌دارند. شما فقط یک رمز اصلی قوی را به خاطر می‌سپارید.

                        قدم آخر، فعال کردن ورود دومرحله‌ای است؛ دست‌کم برای ایمیل و حساب‌های مالی. با این کار حتی اگر کسی رمزتان را پیدا کند، بدون کد روی گوشی شما نمی‌تواند وارد شود.
                        """
                },
                new()
                {
                    Title = "یادگیری برنامه‌نویسی با پروژه‌های کوچک، نه با ویدیوهای طولانی",
                    Category = "Technology",
                    ImageUrl = "/images/sample/technology-learning.jpg",
                    AuthorId = authorId,
                    CreatedDate = now.AddHours(-5),
                    ViewCount = 214,
                    Content = """
                        خیلی از تازه‌کارها ماه‌ها آموزش می‌بینند و در پایان احساس می‌کنند هنوز نمی‌توانند چیزی بسازند. دلیلش ساده است: دیدن کد با نوشتن کد یکی نیست. ذهن ما وقتی یاد می‌گیرد که مجبور شود تصمیم بگیرد و خطاهایش را خودش پیدا کند.

                        پروژه کوچک این فاصله را پر می‌کند. یک برنامه ساده برای ثبت خرج‌های روزانه یا یک سایت خبری با پنل مدیریت، شما را با دیتابیس، فرم‌ها، اعتبارسنجی و احراز هویت روبه‌رو می‌کند؛ دقیقاً همان چیزهایی که در کار واقعی لازم دارید.

                        بهتر است هر پروژه را آن‌قدر کوچک نگه دارید که در چند هفته تمام شود. پروژه تمام‌شده، حتی اگر ساده باشد، از پروژه بزرگی که نصفه رها شده ارزش بیشتری دارد، چون هم می‌توانید نشانش بدهید و هم می‌توانید توضیحش بدهید.

                        وقتی پروژه تمام شد، کدش را در گیت‌هاب بگذارید و یک توضیح کوتاه بنویسید که چطور اجرا می‌شود. همین عادت ساده، در مصاحبه کاری بیشتر از فهرست بلند مهارت‌ها به کارتان می‌آید.
                        """
                },
                new()
                {
                    Title = "دویدن صبحگاهی را از کجا شروع کنیم؟",
                    Category = "Sports",
                    ImageUrl = "/images/sample/sports-running.jpg",
                    AuthorId = authorId,
                    CreatedDate = now.AddHours(-9),
                    ViewCount = 96,
                    Content = """
                        شروع دویدن برای خیلی‌ها با یک تصمیم بزرگ همراه است و با درد زانو در هفته دوم تمام می‌شود. بدن به فشار تازه زمان می‌خواهد تا عادت کند، و عجله کردن معمولاً تنها نتیجه‌اش مصدومیت است.

                        روش مطمئن‌تر این است که چند هفته اول را با ترکیب راه رفتن و دویدن بگذرانید. مثلاً یک دقیقه بدوید و دو دقیقه راه بروید و این چرخه را بیست دقیقه تکرار کنید. هر هفته فقط کمی به سهم دویدن اضافه کنید.

                        کفش مناسب و سطح نرم هم اهمیت دارد. آسفالت سخت نیست که نشود رویش دوید، ولی برای شروع، مسیر پارک یا پیست خاکی فشار کمتری به مفصل‌ها می‌آورد.

                        در نهایت، نظم از سرعت مهم‌تر است. سه جلسه کوتاه در هفته که واقعاً انجامشان می‌دهید، از یک تمرین سنگین که بعدش یک هفته کنار می‌کشید نتیجه بهتری دارد.
                        """
                },
                new()
                {
                    Title = "خواب بهتر با چند تغییر ساده در عادت‌های شبانه",
                    Category = "Health",
                    ImageUrl = "/images/sample/health-sleep.jpg",
                    AuthorId = authorId,
                    CreatedDate = now.AddDays(-1).AddHours(-2),
                    ViewCount = 173,
                    Content = """
                        کیفیت خواب بیشتر از آنکه به تشک گران‌قیمت وابسته باشد، به ساعت‌هایی بستگی دارد که پیش از خواب می‌گذرانیم. بدن ما با نور و نظم تنظیم می‌شود، و هر دو را می‌شود بدون هزینه درست کرد.

                        ثابت نگه داشتن ساعت بیدار شدن، حتی در روزهای تعطیل، مؤثرترین تغییر است. وقتی ساعت بیداری ثابت بماند، خواب شب هم کم‌کم سر جای خودش می‌نشیند.

                        نور صفحه گوشی در ساعت آخر شب به مغز پیام روز می‌دهد. کنار گذاشتن گوشی و کم کردن نور خانه در آن یک ساعت، برای خیلی‌ها تفاوت محسوسی ایجاد می‌کند. قهوه عصرگاهی هم برای بعضی‌ها تا نیمه‌شب اثرش را نگه می‌دارد.

                        اگر با وجود این تغییرها خستگی روزانه ادامه داشت، موضوع را با پزشک در میان بگذارید. گاهی دلیلش چیزی است که با عادت درست نمی‌شود و نیاز به بررسی دارد.
                        """
                },
                new()
                {
                    Title = "بشقاب متعادل یعنی چه و چطور بدون رژیم سخت به آن برسیم؟",
                    Category = "Health",
                    ImageUrl = "/images/sample/health-food.jpg",
                    AuthorId = authorId,
                    CreatedDate = now.AddDays(-2).AddHours(-4),
                    ViewCount = 141,
                    Content = """
                        توصیه‌های تغذیه‌ای آن‌قدر زیاد و متناقض شده‌اند که خیلی‌ها کلاً بی‌خیالش می‌شوند. در حالی که اصل ماجرا ساده‌تر از این حرف‌هاست و به حذف کامل هیچ گروه غذایی نیاز ندارد.

                        یک تصویر ساده کمک می‌کند: نصف بشقاب سبزیجات، یک چهارم پروتئین مثل حبوبات، تخم‌مرغ یا گوشت، و یک چهارم غلات. همین نسبت، بدون شمردن کالری، بیشتر وعده‌ها را متعادل می‌کند.

                        فیبر همان چیزی است که بیشتر ما کم می‌خوریم. نان سبوس‌دار، حبوبات و سبزیجات هم سیر نگه‌تان می‌دارند و هم به گوارش کمک می‌کنند. آب کافی در طول روز هم اغلب با گرسنگی اشتباه گرفته می‌شود.

                        مهم‌تر از یک وعده بی‌نقص، الگوی کلی هفته است. یک غذای سنگین در جمع دوستان چیزی را خراب نمی‌کند، اگر بقیه روزها معقول باشند.
                        """
                },
                new()
                {
                    Title = "فروشگاه‌های کوچک محله چطور در برابر فروشگاه‌های اینترنتی دوام می‌آورند؟",
                    Category = "Business",
                    ImageUrl = "/images/sample/business-shop.jpg",
                    AuthorId = authorId,
                    CreatedDate = now.AddDays(-3).AddHours(-6),
                    ViewCount = 88,
                    Content = """
                        فروشگاه اینترنتی در قیمت و تنوع معمولاً جلو است، ولی فروشگاه محله چیزی دارد که ارسال پستی ندارد: نزدیکی و اعتماد. مشتری جنس را همان لحظه می‌بیند، می‌پرسد و اگر مشکلی بود، به یک آدم واقعی برمی‌گردد.

                        مغازه‌هایی که دوام آورده‌اند معمولاً روی همین برتری سرمایه‌گذاری کرده‌اند. شناختن مشتری‌های ثابت، نگه داشتن کالاهایی که اهل همان محله می‌خواهند و ساعت کاری قابل پیش‌بینی، از تخفیف‌های مقطعی اثر بیشتری دارد.

                        حضور ساده در اینترنت هم کمک می‌کند، بدون اینکه لازم باشد فروشگاه اینترنتی کاملی راه بیندازند. یک صفحه که ساعت کاری، نشانی و کالاهای اصلی را نشان بدهد، مشتری تازه را تا دم در مغازه می‌آورد.

                        درس کلی‌اش برای هر کسب‌وکار کوچکی همین است: لازم نیست در همه چیز از رقیب بزرگ بهتر باشید؛ کافی است در چیزی که برای مشتری شما مهم است، انتخاب روشن‌تری باشید.
                        """
                },
                new()
                {
                    Title = "چرا تماشای فیلم در سینما هنوز تجربه دیگری است؟",
                    Category = "Entertainment",
                    ImageUrl = "/images/sample/entertainment-cinema.jpg",
                    AuthorId = authorId,
                    CreatedDate = now.AddDays(-4).AddHours(-3),
                    ViewCount = 167,
                    Content = """
                        امروز تقریباً هر فیلمی را می‌شود در خانه و با کیفیت خوب دید. با این حال سالن سینما هنوز مخاطب خودش را دارد، و دلیلش فقط اندازه پرده نیست.

                        در سینما فیلم انتخابی است که برایش وقت گذاشته‌اید. گوشی کنار است، مکثی در کار نیست و توجه شما دو ساعت روی یک چیز می‌ماند. همین تمرکز، فیلم متوسط را هم به‌یادماندنی‌تر می‌کند.

                        بخش دیگرش جمعی است. خنده و سکوت سالن با هم اتفاق می‌افتد و واکنش بقیه، تجربه خودتان را پررنگ‌تر می‌کند. این همان چیزی است که تماشای تنها در خانه نمی‌تواند تقلید کند.

                        شاید سینما دیگر راه اصلی فیلم دیدن نباشد، ولی به‌عنوان یک قرار و یک تجربه، هنوز جای خودش را دارد؛ مثل کتاب چاپی که با وجود کتاب الکترونیکی از بین نرفت.
                        """
                },
                new()
                {
                    Title = "شهرها چطور خودشان را با تابستان‌های گرم‌تر وفق می‌دهند؟",
                    Category = "World",
                    ImageUrl = "/images/sample/world-cities.jpg",
                    AuthorId = authorId,
                    CreatedDate = now.AddDays(-5).AddHours(-8),
                    ViewCount = 119,
                    Content = """
                        آسفالت و بتن گرمای روز را جذب می‌کنند و شب پس می‌دهند، برای همین مرکز شهرها معمولاً از اطرافشان گرم‌تر است. شهرهای زیادی در دنیا حالا این موضوع را در طراحی خیابان و ساختمان جدی گرفته‌اند.

                        ساده‌ترین ابزار، درخت است. سایه درخت سطح خیابان را خنک می‌کند و تبخیر برگ‌ها هم دمای هوا را پایین می‌آورد. به همین دلیل کاشت درخت در پیاده‌روها از پروژه‌های تزئینی به زیرساخت شهری تبدیل شده است.

                        رنگ و جنس سطح‌ها هم اثر دارد. بام‌های روشن و پوشش گیاهی روی ساختمان‌ها گرمای کمتری جذب می‌کنند و مصرف برق برای خنک کردن را پایین می‌آورند. باز کردن مسیر باد و نگه داشتن آب باران در شهر هم از همین دسته‌اند.

                        نکته مشترک همه این راه‌حل‌ها این است که ارزان‌تر از جنگیدن با گرما بعد از وقوع آن هستند. شهری که سایه و آب و باد را از اول در نقشه‌اش ببیند، تابستان قابل‌تحمل‌تری خواهد داشت.
                        """
                }
            };
        }

        private static List<Comment> BuildComments(List<NewsArticle> articles, int readerId)
        {
            var now = DateTime.Now;

            // Articles keep the order BuildArticles created them in, so the
            // indexes below point at the security, learning, sleep and
            // cinema pieces.
            return new List<Comment>
            {
                new()
                {
                    NewsId = articles[0].NewsId,
                    UserId = readerId,
                    CommentText = "نکته مدیر رمز عبور برایم تازه بود. از امروز شروع کردم رمزهای تکراری‌ام را عوض کنم.",
                    CreatedDate = now.AddMinutes(-15)
                },
                new()
                {
                    NewsId = articles[1].NewsId,
                    UserId = readerId,
                    CommentText = "دقیقاً مشکل من همین بود؛ کلی آموزش دیدم ولی چیزی نساختم. پروژه کوچک واقعاً فرق دارد.",
                    CreatedDate = now.AddHours(-3)
                },
                new()
                {
                    NewsId = articles[1].NewsId,
                    UserId = readerId,
                    CommentText = "به نظرم نوشتن توضیح اجرا در گیت‌هاب را خیلی‌ها دست‌کم می‌گیرند.",
                    CreatedDate = now.AddHours(-2)
                },
                new()
                {
                    NewsId = articles[3].NewsId,
                    UserId = readerId,
                    CommentText = "ثابت نگه داشتن ساعت بیداری در تعطیلات سخت‌ترین بخشش است، ولی جواب می‌دهد.",
                    CreatedDate = now.AddDays(-1)
                },
                new()
                {
                    NewsId = articles[5].NewsId,
                    UserId = readerId,
                    CommentText = "مغازه سر کوچه ما دقیقاً با همین شناختن مشتری‌ها سرپا مانده است.",
                    CreatedDate = now.AddDays(-2).AddHours(-5)
                },
                new()
                {
                    NewsId = articles[6].NewsId,
                    UserId = readerId,
                    CommentText = "بخش تمرکز را خیلی قبول دارم. در خانه وسط فیلم ده بار گوشی را چک می‌کنم.",
                    CreatedDate = now.AddDays(-3).AddHours(-7)
                }
            };
        }
    }
}
