using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace PetShop
{
    internal class Program
    {
        // ===== Сховище записів «Товар»: паралельні масиви =====
        const int Capacity = 100;                          // місткість сховища (не змінюється)
        static int[] ids = new int[Capacity];              // номер запису — призначає програма
        static string[] articles = new string[Capacity];   // артикул (літери й цифри)
        static string[] names = new string[Capacity];      // назва товару
        static string[] animals = new string[Capacity];    // для якої тварини
        static int[] categoryCodes = new int[Capacity];    // код категорії з довідника (не назва!)
        static double[] weights = new double[Capacity];    // вага або об'єм, кг / л
        static double[] prices = new double[Capacity];     // ціна, грн
        static int[] stocks = new int[Capacity];           // залишок на складі, шт.
        static int[] expiryDays = new int[Capacity];       // термін придатності: днів до кінця (0 — без терміну)
        static int count = 0;                              // скільки записів зайнято
        static int nextId = 1;                             // номер для наступного запису

        // ===== Довідник категорій: друга сутність, теж паралельні масиви =====
        const int CategoryCapacity = 20;                             // місткість довідника
        static int[] categoryIds = new int[CategoryCapacity];        // код категорії
        static string[] categoryNames = new string[CategoryCapacity];// назва категорії (унікальна)
        static bool[] categoryActive = new bool[CategoryCapacity];   // чи активна (вимкнену не пропонуємо)
        static int categoryCount = 0;                                // скільки позицій у довіднику
        static int nextCategoryId = 1;                               // код для наступної позиції

        // ===== Користувачі: третя сутність, паралельні масиви =====
        const int UserCapacity = 20;                            // місткість
        static int[] userIds = new int[UserCapacity];           // код користувача
        static string[] logins = new string[UserCapacity];      // логін (унікальний, без урахування регістру)
        static int[] hashes = new int[UserCapacity];            // відбиток пароля — САМ пароль не зберігаємо
        static string[] fullNames = new string[UserCapacity];   // прізвище та ім'я
        static string[] roles = new string[UserCapacity];       // "користувач" або "адміністратор"
        static bool[] userActive = new bool[UserCapacity];      // чи активний
        static int userCount = 0;                               // скільки користувачів
        static int nextUserId = 1;                              // код для наступного
        static int currentUser = -1;                            // індекс того, хто увійшов; -1 — ніхто не увійшов

        static bool hasChanges = false;                         // чи є незбережені зміни
        const char Separator = ',';                             // роздільник полів у CSV — в одному місці

        // Назви стовпців зведеної таблиці — для якої тварини
        static string[] animalGroups = { "кішки", "собаки", "птахи", "гризуни", "інші" };

        // Номер стовпця (0..4) для тварини; усе, чого немає в переліку, — «інші»
        static int AnimalGroupIndex(string animal)
        {
            string a = animal.ToLower();
            for (int j = 0; j < animalGroups.Length - 1; j++)   // останній стовпець «інші» не порівнюємо
            {
                if (a == animalGroups[j]) return j;
            }
            return animalGroups.Length - 1;
        }

        // Будує сітку «категорія × тварина»: у комірці кількість товарів або сумарний залишок
        static double[,] BuildGrid(bool sumStocks)
        {
            double[,] grid = new double[categoryCount, animalGroups.Length];   // новий масив уже заповнений нулями

            for (int k = 0; k < count; k++)
            {
                int row = CategoryIndex(categoryCodes[k]);   // рядок — індекс категорії в довіднику
                int col = AnimalGroupIndex(animals[k]);      // стовпець — група тварин
                if (row >= 0)
                {
                    grid[row, col] += sumStocks ? stocks[k] : 1;   // один метод, два режими
                }
            }
            return grid;
        }

        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.InputEncoding = Encoding.UTF8;    // щоб правильно читалися українські літери
            Console.WriteLine($"Папка з файлами даних: {AppContext.BaseDirectory}");
            LoadAll();                                // автоматичне завантаження при запуску
            CreateFirstAdmin();                       // тільки якщо в users.txt нікого немає

            while (true)
            {
                currentUser = StartScreen();          // поки не увійшов — меню немає
                if (currentUser == -1) break;         // обрали «вийти з програми»
                Console.Clear();
                Console.WriteLine($"Вітаємо, {fullNames[currentUser]} ({roles[currentUser]})!");
                RunMenu();
            }
            if (hasChanges && ReadYesNo("Є незбережені зміни. Зберегти перед виходом? (так/ні): "))
            {
                SaveAll();
            }
            Console.WriteLine("До побачення.");
        }

        // Стартовий екран: вхід, реєстрація або вихід. Повертає індекс того, хто увійшов, або -1
        static int StartScreen()
        {
            while (true)
            {
                Console.WriteLine("=== Зоомагазин: вхід ===");
                Console.WriteLine("1 — увійти");
                Console.WriteLine("2 — зареєструватися");
                Console.WriteLine("0 — вийти з програми");
                Console.Write("Ваш вибір: ");
                string choice = Console.ReadLine();
                Console.WriteLine();
                if (choice == "1")
                {
                    int index = Login();
                    if (index != -1) return index;
                    Pause();
                }
                else if (choice == "2") { Register(); Pause(); }
                else if (choice == "0") return -1;
                else { Console.WriteLine("Немає такого пункту."); Pause(); }
            }
        }

        // Головне меню для того, хто увійшов
        static void RunMenu()
        {
            bool running = true;                      // поки true — меню крутиться

            while (running)
            {
                ShowMenu();
                string choice = Console.ReadLine();   // пункт меню читаємо рядком — Enter і літери не валять програму
                Console.WriteLine();

                switch (choice)
                {
                    case "1": ShowAllProducts(); Pause(); break;
                    case "2": AddProduct(); Pause(); break;
                    case "3": SearchProducts(); Pause(); break;
                    case "4": EditProduct(); Pause(); break;
                    case "5": DeleteProduct(); Pause(); break;
                    case "6": ShowTableCategory(); Pause(); break;
                    case "7": if (CheckAdmin()) SaveAll(); Pause(); break;
                    case "8":
                        if (CheckAdmin() && (!hasChanges || ReadYesNo("Є незбережені зміни, вони пропадуть. Продовжити? (так/ні): ")))
                        {
                            LoadAll();
                        }
                        Pause();
                        break;
                    case "9": CsvMenu(); Pause(); break;
                    case "10": TESTProducts(); Pause(); break;
                    case "11": ShowAbout(); Pause(); break;
                    case "12": RunPriceTable(); Pause(); break;
                    case "13": RunSalesTable(); Pause(); break;
                    case "14": ShowTotals(); Pause(); break;
                    case "15": ManageCategories(); Pause(); break;
                    case "16": ShowCodesChar(); Pause(); break;
                    case "17": ChangePassword(); Pause(); break;
                    case "18": ShowHash(); Pause(); break;
                    case "0": running = false; break;          // вихід з облікового запису — назад на стартовий екран
                    default: Console.WriteLine("Немає такого пункту. Спробуйте ще раз."); Pause(); break;
                }
            }
            currentUser = -1;                         // вийшли з облікового запису
            Console.Clear();
        }

        // Виводить головне меню залежно від ролі: користувач бачить менше пунктів
        static void ShowMenu()
        {
            bool admin = IsAdmin();
            Console.WriteLine($"=== Зоомагазин === ({logins[currentUser]}, {roles[currentUser]})");
            Console.WriteLine("1 — показати всі записи");
            if (admin) Console.WriteLine("2 — додати запис");
            Console.WriteLine("3 — знайти за умовою");
            if (admin) Console.WriteLine("4 — змінити запис");
            if (admin) Console.WriteLine("5 — видалити запис");
            Console.WriteLine("6 — зведена таблиця");
            if (admin)
            {
                Console.WriteLine("7 — зберегти у файл");
                Console.WriteLine("8 — завантажити з файлу");
                Console.WriteLine("9 — експорт / імпорт CSV");
                Console.WriteLine("10 — заповнити тестовими записами");
            }
            Console.WriteLine("11 — довідка");
            Console.WriteLine("12 — таблиця вартості корму за вагою");
            Console.WriteLine("13 — продажі за категоріями й днями тижня");
            Console.WriteLine("14 — підсумки");
            if (admin) Console.WriteLine("15 — довідник категорій");
            Console.WriteLine("16 — дослід: коди символів і байти UTF-8");
            Console.WriteLine("17 — змінити пароль");
            Console.WriteLine("18 — дослід: відбиток пароля");
            Console.WriteLine("0 — вийти з облікового запису");
            Console.Write("Ваш вибір: ");
        }

        // Пауза перед поверненням у меню та очищення екрана
        static void Pause()
        {
            Console.WriteLine("\nНатисніть будь-яку клавішу...");
            Console.ReadKey(true);                    // true — натиснутий символ не показується
            Console.Clear();
        }

        // Довідка: тема, головна сутність і поля застосунку з типами
        static void ShowAbout()
        {
            Console.WriteLine("Тема: Зоомагазин");
            Console.WriteLine("Сутності: Користувач · Товар · Категорія (довідник)");
            Console.WriteLine("Головна сутність: Товар. Полів: 8.");
            Console.WriteLine();
            Console.WriteLine($"  {"Поле",-28}Тип");
            Console.WriteLine($"  {"артикул",-28}string");
            Console.WriteLine($"  {"назва",-28}string");
            Console.WriteLine($"  {"для якої тварини",-28}string");
            Console.WriteLine($"  {"код категорії (довідник)",-28}int");
            Console.WriteLine($"  {"вага або об'єм",-28}double");
            Console.WriteLine($"  {"ціна",-28}double");
            Console.WriteLine($"  {"залишок",-28}int");
            Console.WriteLine($"  {"термін придатності",-28}int");
            Console.WriteLine();
            Console.WriteLine("Підсумкова величина: залишки за категоріями");
            Console.WriteLine("і товар із близьким терміном придатності.");
        }

        // Читає дробове число в межах [min; max]; питає знову, доки не введуть правильно
        // Приймає і кому, і крапку
        static double ReadDouble(string prompt, double min, double max)
        {
            while (true)
            {
                Console.Write(prompt);
                string text = Console.ReadLine();
                if (text == null) text = "";
                text = text.Trim().Replace(',', '.');

                if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double value))
                {
                    Console.WriteLine("Помилка: потрібно ввести число.");
                    continue;                         // питаємо знову
                }
                if (value < min || value > max)
                {
                    Console.WriteLine($"Помилка: число має бути від {min} до {max}.");
                    continue;
                }
                return value;                         // прийнятне значення — повертаємо
            }
        }

        // Читає ціле число в межах [min; max]; питає знову, доки не введуть правильно
        static int ReadInt(string prompt, int min, int max)
        {
            while (true)
            {
                Console.Write(prompt);
                if (!int.TryParse(Console.ReadLine(), out int value))
                {
                    Console.WriteLine("Помилка: потрібно ввести ціле число.");
                    continue;
                }
                if (value < min || value > max)
                {
                    Console.WriteLine($"Помилка: число має бути від {min} до {max}.");
                    continue;
                }
                return value;
            }
        }

        // Знижка залежно від ваги: від 3 кг — 5 %, від 5 кг — 10 %
        static double GetDiscount(double weight)//отримати знижку
        {
            if (weight >= 5) return 0.10;
            if (weight >= 3) return 0.05;
            return 0;
        }

        // Повертає вартість корму з урахуванням знижки (нічого не виводить)
        static double CalculateCost(double weight, double pricePerKg)//обчислити вартість
        {
            return weight * pricePerKg * (1 - GetDiscount(weight));
        }

        // Пункт 2: питає межі й крок, потім будує таблицю
        static void RunPriceTable()//запустити таблицю цін
        {
            double from = ReadDouble("Вага від, кг: ", 0.1, 50);
            double to = ReadDouble("Вага до, кг: ", from, 50);    // «до» не може бути меншим за «від»
            double step = ReadDouble("Крок, кг: ", 0.1, 10);       // нульовий і від'ємний крок не пройдуть

            if ((to - from) / step + 1 > 50)
            {
                Console.WriteLine("Помилка: забагато рядків (більше 50). Збільште крок.");
                return;
            }
            Console.WriteLine();
            ShowPriceTable(from, to, step);
        }

        // Табулювання: вартість корму від from до to з кроком step
        static void ShowPriceTable(double from, double to, double step)
        {
            const double pricePerKg = 120.0;          // грн за 1 кг корму

            Console.WriteLine($"Ціна корму: {pricePerKg:F2} грн/кг");
            Console.WriteLine($"{"Вага, кг",10}{"Вартість, грн",16}{"Зі знижкою, грн",18}");
            Console.WriteLine(new string('-', 44));

            // 1e-9 — запас, щоб через похибку дробових чисел не зникла остання стрічка
            for (double x = from; x <= to + 1e-9; x += step)
            {
                double fullCost = x * pricePerKg;
                double cost = CalculateCost(x, pricePerKg);         // метод повертає, а виводимо тут
                Console.WriteLine($"{x,10:F2}{fullCost,16:F2}{cost,18:F2}");
            }
        }

        // Навчальні дані: скільки товарів категорії row продано в день col (від 2 до 10)
        static int GetSold(int row, int col)//отримати продане
        {
            return (row * 7 + col * 3) % 9 + 2;
        }

        // Пункт 3: питає розміри таблиці, потім будує її
        static void RunSalesTable()//запустити таблицю продажів
        {
            string[] categories = { "Корм", "Ласощі", "Іграшки", "Аксесуари", "Гігієна", "Ветпрепарати" };
            string[] days = { "Пн", "Вт", "Ср", "Чт", "Пт", "Сб", "Нд" };

            int rows = ReadInt($"Скільки категорій показати (1–{categories.Length}): ", 1, categories.Length);
            int cols = ReadInt($"Скільки днів показати (1–{days.Length}): ", 1, days.Length);
            Console.WriteLine();
            ShowSalesTable(categories, days, rows, cols);
        }

        // Таблиця з двома входами: рядки — категорії, стовпці — дні тижня; праворуч і знизу — підсумки
        static void ShowSalesTable(string[] categories, string[] days, int rows, int cols)//показати таблицю продажів
        {
            Console.WriteLine("Продано товарів, шт.");

            // шапка
            Console.Write($"{"Категорія",-14}");
            for (int col = 0; col < cols; col++)
            {
                Console.Write($"{days[col],6}");
            }
            Console.WriteLine($"{"Разом",8}");
            Console.WriteLine(new string('-', 14 + 6 * cols + 8));

            int[] colTotals = new int[cols];          // підсумки стовпців — зовні, збираються з усіх рядків
            int grandTotal = 0;

            for (int row = 0; row < rows; row++)
            {
                int rowTotal = 0;                     // підсумок рядка — для кожного рядка з нуля
                Console.Write($"{categories[row],-14}");
                for (int col = 0; col < cols; col++)
                {
                    int sold = GetSold(row, col);
                    Console.Write($"{sold,6}");       // Write — клітинки в один рядок
                    rowTotal += sold;
                    colTotals[col] += sold;
                }
                Console.WriteLine($"{rowTotal,8}");   // WriteLine після внутрішнього циклу — новий рядок
                grandTotal += rowTotal;
            }

            // рядок підсумків під таблицею
            Console.WriteLine(new string('-', 14 + 6 * cols + 8));
            Console.Write($"{"Разом",-14}");
            for (int col = 0; col < cols; col++)
            {
                Console.Write($"{colTotals[col],6}");
            }
            Console.WriteLine($"{grandTotal,8}");     // загальний підсумок у правому нижньому куті
        }

        // Читає непорожній текст, перепитує при порожньому введенні; результат уже нормалізований
        static string ReadText(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string input = Normalize(Console.ReadLine());
                if (input.Length > 0)
                {
                    return input;
                }
                Console.WriteLine("Помилка: значення не може бути порожнім.");
            }
        }

        // ---------- Товари (лаба 10) ----------

        // Додає новий товар: збирає поля з перевіркою, номер призначає програма
        static void AddProduct()//додає новий товар
        {
            if (!CheckAdmin()) return;                // захист у самому методі, а не тільки в меню
            if (count == Capacity)                    // перевірка ДО введення
            {
                Console.WriteLine("Сховище заповнене, видаліть щось зайве.");
                return;
            }
            if (ActiveCategoryCount() == 0)
            {
                Console.WriteLine("У довіднику немає активних категорій. Спершу додайте категорію (пункт 15).");
                return;
            }
            // 1) збираємо всі поля в локальні змінні
            string article = ReadText("Артикул (3–12 символів: латинські літери, цифри, дефіс): ");
            while (!LooksLikeArticle(article) || FindProductByArticle(article) != -1)
            {
                if (!LooksLikeArticle(article))
                    Console.WriteLine("Помилка: 3–12 символів, тільки латинські літери, цифри й дефіс.");
                else
                    Console.WriteLine($"Помилка: товар з артикулом {article.ToUpper()} уже є.");   // артикул має бути унікальним
                article = ReadText("Артикул: ");
            }
            string name = ReadText("Назва: ");
            while (name.Length > 60 || !LooksLikeTitle(name))
            {
                Console.WriteLine("Помилка: до 60 символів; літери, цифри, пробіл, дефіс, апостроф, кома, крапка, лапки; щонайменше 2 літери.");
                name = ReadText("Назва: ");
            }
            string animal = ReadName("Для якої тварини: ");
            int categoryCode = PickCategory();        // вибір зі списку замість коду наосліп
            double weight = ReadDouble("Вага або об'єм, кг/л: ", 0.01, 1000);
            double price = ReadDouble("Ціна, грн: ", 0.01, 1000000);
            int stock = ReadInt("Залишок, шт. (0–100000): ", 0, 100000);
            int expiry = ReadInt("Термін придатності, днів (0 — без терміну): ", 0, 3650);

            // 2) записуємо в масиви
            SaveProducts(article, name, animal, categoryCode, weight, price, stock, expiry);

            Console.WriteLine($"Додано товар №{ids[count - 1]}.");   // count уже збільшили, тому -1
        }

        // Записує один товар у всі масиви під індексом count. Єдине місце, де заповнюються масиви
        static void SaveProducts(string article, string name, string animal, int categoryCode,
                                 double weight, double price, int stock, int expiry)
        {
            ids[count] = nextId;
            articles[count] = article.ToUpper();
            names[count] = name;
            animals[count] = animal;
            categoryCodes[count] = categoryCode;
            weights[count] = weight;
            prices[count] = price;
            stocks[count] = stock;
            expiryDays[count] = expiry;

            count++;                                  // тільки ПІСЛЯ присвоєнь
            nextId++;
            hasChanges = true;
        }

        // Виводить усі товари таблицею з вирівняними стовпцями
        static void ShowAllProducts()
        {
            if (count == 0)
            {
                Console.WriteLine("Записів поки немає.");
                return;
            }
            ShowTableTop();
            for (int i = 0; i < count; i++)           // до count, а не до Capacity
            {
                PrintProduct(i);
            }
            Console.WriteLine(new string('-', 99));
            Console.WriteLine($"Записів: {count}.");
            ShowSummary();
        }

        // Заповнює сховище 6 готовими записами без запитань
        static void TESTProducts()//заповнює тестовими записами
        {
            if (!CheckAdmin()) return;                // захист у самому методі, а не тільки в меню
            if (count + 6 > Capacity)
            {
                Console.WriteLine("Недостатньо місця для тестових записів.");
                return;
            }
            SaveProducts("RC-1001", "Корм Royal Canin", "кішки", FindOrAddCategory("Корм"), 2.0, 780, 14, 240);
            SaveProducts("PD-2040", "Корм Pedigree", "собаки", FindOrAddCategory("Корм"), 10.0, 1450, 6, 25);
            SaveProducts("DR-0310", "Ласощі Dreamies", "кішки", FindOrAddCategory("Ласощі"), 0.06, 45, 40, 12);
            SaveProducts("TY-5500", "М'ячик гумовий", "собаки", FindOrAddCategory("Іграшки"), 0.15, 120, 25, 0);
            SaveProducts("VT-7015", "Вітаміни для птахів", "птахи", FindOrAddCategory("Ветпрепарати"), 0.05, 95, 8, 90);
            SaveProducts("SH-3302", "Шампунь для собак", "собаки", FindOrAddCategory("Гігієна"), 0.25, 210, 11, 400);

            Console.WriteLine($"Додано 6 тестових записів. Усього записів: {count}.");
        }

        // Сумарний залишок товарів заданої категорії (нічого не виводить)
        static int TotalStockByCategory(int[] categoryCodes, int[] stocks, int count, int code)//загальний залишок за категорією
        {
            int sum = 0;
            for (int i = 0; i < count; i++)
            {
                if (categoryCodes[i] == code) sum += stocks[i];
            }
            return sum;
        }

        // Скільки товарів мають термін придатності, що спливає протягом days днів
        static int CountShortTerm(int[] expiryDays, int count, int days)//порахувати з коротким терміном
        {
            int n = 0;
            for (int i = 0; i < count; i++)
            {
                if (expiryDays[i] > 0 && expiryDays[i] <= days) n++;   // 0 — товар без терміну
            }
            return n;
        }

        // Виводить підсумки під таблицею: залишки за категоріями та товари з близьким терміном
        static void ShowSummary()//показати підсумки
        {
            if (count == 0) return;                   // порожнє сховище — підсумків немає
            Console.WriteLine("Залишки за категоріями:");
            for (int i = 0; i < count; i++)
            {
                bool seenBefore = false;              // чи зустрічалась ця категорія раніше
                for (int j = 0; j < i; j++)
                {
                    if (categoryCodes[j] == categoryCodes[i])
                    {
                        seenBefore = true;
                        break;                        // break у циклі for — вихід із циклу
                    }
                }
                if (!seenBefore)
                {
                    int total = TotalStockByCategory(categoryCodes, stocks, count, categoryCodes[i]);
                    Console.WriteLine($"  {FitText(CategoryName(categoryCodes[i]), 13)} {total,5} шт.");
                }
            }
            Console.WriteLine($"Товарів із терміном до 30 днів: {CountShortTerm(expiryDays, count, 30)} з {count}.");
        }

        // ---------- Пошук, зміна, видалення, підсумки (лаба 11) ----------

        // Читає відповідь «так/ні», повертає true або false
        static bool ReadYesNo(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string input = Console.ReadLine();
                if (input != null)
                {
                    input = input.Trim().ToLower();
                    if (input == "так" || input == "т") return true;
                    if (input == "ні" || input == "н") return false;
                }
                Console.WriteLine("Помилка: введіть «так» або «ні».");
            }
        }

        // Шапка таблиці товарів
        static void ShowTableTop()
        {
            Console.WriteLine($"{"№",4} {"Артикул",-12}{"Назва",-22}{"Тварина",-10}{"Категорія",-14}{"Вага",8}{"Ціна, грн",11}{"Залишок",9}{"Термін",8}");
            Console.WriteLine(new string('-', 99));
        }

        // Один рядок таблиці — товар з індексом i
        static void PrintProduct(int i)
        {
            string term = expiryDays[i] == 0 ? "—" : expiryDays[i].ToString();
            Console.WriteLine($"{ids[i],4} {articles[i],-12}{FitText(names[i], 21)} {FitText(animals[i], 9)} {FitText(CategoryName(categoryCodes[i]), 13)} {weights[i],8:F2}{prices[i],11:F2}{stocks[i],9}{term,8}");
        }

        // Пошук за частиною назви: виводить усі збіги таблицею й кількість знайденого
        static void SearchByName()
        {
            string query = ReadText("Частина назви: ");   // ReadText уже прибрав зайві пробіли
            int found = 0;                            // лічильник збігів — до циклу

            for (int i = 0; i < count; i++)
            {
                if (HasText(names[i], query, false))  // без урахування регістру
                {
                    if (found == 0) ShowTableTop();   // шапку друкуємо тільки при першому збігу
                    PrintProduct(i);
                    found++;
                }
            }

            if (found == 0)
                Console.WriteLine($"Товарів, у назві яких є «{query}», не знайдено.");
            else
                Console.WriteLine($"Знайдено: {found}.");
        }

        // Пошук за діапазоном ціни; верхня межа не може бути меншою за нижню
        static void SearchByPrice()
        {
            double from = ReadDouble("Ціна від, грн: ", 0, 1000000);
            double to = ReadDouble("Ціна до, грн: ", 0, 1000000);
            while (to < from)
            {
                Console.WriteLine($"Помилка: верхня межа ({to}) менша за нижню ({from}).");
                to = ReadDouble("Ціна до, грн: ", 0, 1000000);
            }

            int found = 0;
            for (int i = 0; i < count; i++)
            {
                if (prices[i] >= from && prices[i] <= to)
                {
                    if (found == 0) ShowTableTop();
                    PrintProduct(i);
                    found++;
                }
            }

            if (found == 0)
                Console.WriteLine($"Товарів у діапазоні {from}–{to} грн не знайдено.");
            else
                Console.WriteLine($"Знайдено: {found}.");
        }

        // Пункт 3: вибір виду пошуку
        static void SearchProducts()
        {
            if (count == 0)
            {
                Console.WriteLine("Сховище порожнє, шукати нічого.");
                return;
            }
            Console.WriteLine("1 — за частиною назви");
            Console.WriteLine("2 — за діапазоном ціни");
            Console.WriteLine("3 — по всіх текстових полях");
            int kind = ReadInt("Вид пошуку: ", 1, 3);
            Console.WriteLine();
            if (kind == 1) SearchByName();
            else if (kind == 2) SearchByPrice();
            else SearchAllFields();
        }

        // Індекс товару з таким артикулом (без урахування регістру) або -1
        static int FindProductByArticle(string article)
        {
            for (int i = 0; i < count; i++)
            {
                if (articles[i].ToUpper() == article.ToUpper()) return i;
            }
            return -1;
        }

        // Повертає індекс запису з заданим номером або -1, якщо такого немає
        static int FindIndexById(int id)
        {
            for (int i = 0; i < count; i++)
            {
                if (ids[i] == id) return i;           // знайшли — виходимо одразу
            }
            return -1;                                // дійшли до кінця — немає
        }

        // Зміна текстового поля: порожній Enter лишає поточне значення
        static string EditText(string prompt, string current)//редагувати текст(якщо артикул некоректний, лишається старий)
        {
            Console.Write($"{prompt} [{current}]: ");
            string input = Normalize(Console.ReadLine());
            if (input.Length == 0) return current;
            return input;
        }

        // Зміна цілого поля: порожній Enter або помилка лишають поточне значення
        static int EditInt(string prompt, int current, int min, int max)//змінити ціле число
        {
            Console.Write($"{prompt} [{current}]: ");
            string input = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(input)) return current;
            if (int.TryParse(input, out int value) && value >= min && value <= max) return value;
            Console.WriteLine($"  Некоректне значення (потрібно {min}–{max}), лишаю {current}.");
            return current;
        }

        // Зміна дробового поля (приймає і кому, і крапку)
        static double EditDouble(string prompt, double current, double min, double max)//змінити дробове число
        {
            Console.Write($"{prompt} [{current}]: ");
            string input = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(input)) return current;
            input = input.Trim().Replace(',', '.');
            if (double.TryParse(input, NumberStyles.Float, CultureInfo.InvariantCulture, out double value)
                && value >= min && value <= max) return value;
            Console.WriteLine($"  Некоректне значення (потрібно {min}–{max}), лишаю {current}.");
            return current;
        }

        // Пункт 4: зміна запису за номером. Номер не редагується
        static void EditProduct()//змінити товар
        {
            if (!CheckAdmin()) return;                // захист у самому методі, а не тільки в меню
            if (count == 0)
            {
                Console.WriteLine("Сховище порожнє.");
                return;
            }

            int id = ReadInt("Номер товару: ", 1, int.MaxValue);
            int index = FindIndexById(id);
            if (index == -1)                          // обов'язкова перевірка перед використанням
            {
                Console.WriteLine($"Товару №{id} немає.");
                return;
            }

            Console.WriteLine($"Зміна товару №{id}. Порожній Enter — лишити як є.");

            string article = EditText("Артикул", articles[index]);
            int sameArticle = FindProductByArticle(article);
            if (!LooksLikeArticle(article))
            {
                Console.WriteLine("  Некоректний артикул, лишаю старий.");
                article = articles[index];
            }
            else if (sameArticle != -1 && sameArticle != index)   // такий артикул уже в ІНШОГО товару
            {
                Console.WriteLine("  Такий артикул уже є в іншого товару, лишаю старий.");
                article = articles[index];
            }
            articles[index] = article.ToUpper();
            string name = EditText("Назва", names[index]);
            if (name.Length > 60 || !LooksLikeTitle(name))
            {
                Console.WriteLine("  Некоректна назва, лишаю стару.");
                name = names[index];
            }
            names[index] = name;
            string animal = EditText("Для якої тварини", animals[index]);
            if (!LooksLikeName(animal))
            {
                Console.WriteLine("  Тільки літери, пробіл, дефіс, апостроф; лишаю як було.");
                animal = animals[index];
            }
            animals[index] = animal;
            if (ActiveCategoryCount() > 0 &&          // якщо всі категорії вимкнені — вибирати нема з чого
                ReadYesNo($"Змінити категорію [{CategoryName(categoryCodes[index])}]? (так/ні): "))
            {
                categoryCodes[index] = PickCategory();
            }
            weights[index] = EditDouble("Вага або об'єм, кг/л", weights[index], 0.01, 1000);
            prices[index] = EditDouble("Ціна, грн", prices[index], 0.01, 1000000);
            stocks[index] = EditInt("Залишок, шт.", stocks[index], 0, 100000);
            expiryDays[index] = EditInt("Термін придатності, днів", expiryDays[index], 0, 3650);

            hasChanges = true;
            Console.WriteLine($"Товар №{id} оновлено.");
        }

        // Пункт 5: видалення товару за номером зі зсувом усіх масивів і підтвердженням
        static void DeleteProduct()
        {
            if (!CheckAdmin()) return;                // захист у самому методі, а не тільки в меню
            if (count == 0)                           // перевірка 1: порожнє сховище
            {
                Console.WriteLine("Сховище порожнє.");
                return;
            }

            int id = ReadInt("Номер товару для видалення: ", 1, int.MaxValue);
            int index = FindIndexById(id);
            if (index == -1)                          // перевірка 2: немає такого номера
            {
                Console.WriteLine($"Товару №{id} немає.");
                return;
            }

            if (!ReadYesNo($"Видалити товар №{id} ({names[index]}, {articles[index]})? (так/ні): "))
            {                                         // перевірка 3: користувач передумав
                Console.WriteLine("Скасовано.");
                return;
            }

            // зсув: усе, що після index, переїжджає на одну позицію вліво — у ВСІХ масивах
            for (int i = index; i < count - 1; i++)   // до count - 1, бо беремо i + 1
            {
                ids[i] = ids[i + 1];
                articles[i] = articles[i + 1];
                names[i] = names[i + 1];
                animals[i] = animals[i + 1];
                categoryCodes[i] = categoryCodes[i + 1];
                weights[i] = weights[i + 1];
                prices[i] = prices[i + 1];
                stocks[i] = stocks[i + 1];
                expiryDays[i] = expiryDays[i + 1];
            }
            count--;                                  // останній запис тепер поза count
            hasChanges = true;

            Console.WriteLine($"Товар №{id} видалено. Лишилося записів: {count}.");
        }

        // Рахує всі підсумки за ОДИН прохід масиву. Нічого не виводить — результати через out
        static void CalcTotals(out int total, out int totalStock, out int expiringSoon,
                               out double maxPrice, out int maxId,
                               out double minPrice, out int minId,
                               out double avgPrice)
        {
            total = count;
            totalStock = 0;
            expiringSoon = 0;
            if (count == 0)                           // порожнє сховище: out-параметрам все одно треба значення
            {
                maxPrice = 0; maxId = -1;
                minPrice = 0; minId = -1;
                avgPrice = 0;
                return;
            }

            maxPrice = prices[0]; maxId = ids[0];     // max і min починаємо з ПЕРШОГО елемента, а не з нуля
            minPrice = prices[0]; minId = ids[0];
            double sum = 0;

            for (int i = 0; i < count; i++)           // один-єдиний цикл
            {
                sum += prices[i];
                totalStock += stocks[i];
                if (expiryDays[i] > 0 && expiryDays[i] <= 30) expiringSoon++;
                if (prices[i] > maxPrice) { maxPrice = prices[i]; maxId = ids[i]; }
                if (prices[i] < minPrice) { minPrice = prices[i]; minId = ids[i]; }
            }

            avgPrice = sum / count;                   // count тут точно > 0
        }

        // Пункт 14: виводить підсумки, отримані з CalcTotals
        static void ShowTotals()//показати підсумки
        {
            if (count == 0)
            {
                Console.WriteLine("Сховище порожнє — підсумків немає.");
                return;
            }

            CalcTotals(out int total, out int totalStock, out int expiringSoon,
                       out double maxPrice, out int maxId,
                       out double minPrice, out int minId,
                       out double avgPrice);

            Console.WriteLine($"Кількість записів:       {total}");
            Console.WriteLine($"Загальний залишок:       {totalStock} шт.");
            Console.WriteLine($"Термін до 30 днів:       {expiringSoon} з {total}");
            Console.WriteLine($"Найдорожчий товар:       №{maxId}, {maxPrice:F2} грн");
            Console.WriteLine($"Найдешевший товар:       №{minId}, {minPrice:F2} грн");
            Console.WriteLine($"Середня ціна:            {avgPrice:F2} грн");
        }

        // ---------- Довідник категорій (лаба 12) ----------

        // Індекс категорії з кодом id у довіднику або -1
        static int CategoryIndex(int id)//індекс категорії за кодом
        {
            for (int i = 0; i < categoryCount; i++)
            {
                if (categoryIds[i] == id) return i;
            }
            return -1;
        }

        // Назва категорії за кодом; якщо коду немає — «(невідома)», а не падіння
        static string CategoryName(int id)//назва категорії за кодом
        {
            int i = CategoryIndex(id);
            return i >= 0 ? categoryNames[i] : "(невідома)";
        }

        // Індекс категорії за назвою без урахування регістру або -1
        static int FindCategoryByName(string name)
        {
            for (int i = 0; i < categoryCount; i++)
            {
                if (categoryNames[i].ToLower() == name.ToLower()) return i;
            }
            return -1;
        }

        // Записує нову категорію в довідник. Єдине місце, де заповнюються масиви довідника
        static void SaveCategory(string name)//зберегти категорію
        {
            categoryIds[categoryCount] = nextCategoryId;
            categoryNames[categoryCount] = name;
            categoryActive[categoryCount] = true;
            categoryCount++;
            nextCategoryId++;
            hasChanges = true;
        }

        // Додавання категорії з перевіркою на унікальність назви
        static void AddCategory()
        {
            if (categoryCount == CategoryCapacity)
            {
                Console.WriteLine("Довідник заповнений.");
                return;
            }
            string name = ReadName("Назва категорії: ");
            if (FindCategoryByName(name) != -1)
            {
                Console.WriteLine($"Категорія «{name}» вже є в довіднику.");
                return;
            }
            SaveCategory(name);
            Console.WriteLine($"Додано категорію №{categoryIds[categoryCount - 1]} «{name}».");
        }

        // Перегляд усіх позицій довідника з позначкою активності
        static void ShowCategories()
        {
            if (categoryCount == 0)
            {
                Console.WriteLine("Довідник категорій порожній.");
                return;
            }
            Console.WriteLine($"{"Код",4}  {"Категорія",-15}{"Стан",-10}");
            Console.WriteLine(new string('-', 31));
            for (int i = 0; i < categoryCount; i++)
            {
                string state = categoryActive[i] ? "активна" : "вимкнена";
                Console.WriteLine($"{categoryIds[i],4}  {FitText(categoryNames[i], 14)} {state,-10}");
            }
        }

        // Вимкнення/увімкнення категорії. Позицію НЕ видаляємо, щоб старі товари не втратили назву
        static void TurnOnOrOffCategory()//перемикання стану категорії
        {
            if (categoryCount == 0)
            {
                Console.WriteLine("Довідник категорій порожній.");
                return;
            }
            ShowCategories();
            int id = ReadInt("Код категорії: ", 1, int.MaxValue);
            int i = CategoryIndex(id);
            if (i == -1)
            {
                Console.WriteLine($"Категорії з кодом {id} немає.");
                return;
            }
            categoryActive[i] = !categoryActive[i];     // ! — перемикає true ↔ false
            hasChanges = true;
            Console.WriteLine($"Категорія «{categoryNames[i]}» тепер {(categoryActive[i] ? "активна" : "вимкнена")}.");
        }

        // Пункт 15: підменю довідника
        static void ManageCategories()//підменю довідника
        {
            if (!CheckAdmin()) return;                // захист у самому методі, а не тільки в меню
            Console.WriteLine("1 — показати довідник");
            Console.WriteLine("2 — додати категорію");
            Console.WriteLine("3 — вимкнути / увімкнути категорію");
            int action = ReadInt("Дія: ", 1, 3);
            Console.WriteLine();
            if (action == 1) ShowCategories();
            else if (action == 2) AddCategory();
            else TurnOnOrOffCategory();
        }

        // Скільки активних категорій у довіднику
        static int ActiveCategoryCount()//порахувати активні категорії
        {
            int n = 0;
            for (int i = 0; i < categoryCount; i++)
            {
                if (categoryActive[i]) n++;
            }
            return n;
        }

        // Показує активні категорії й повертає код обраної. Вимкнені не пропонуються
        static int PickCategory()//вибір категорії зі списку
        {
            Console.WriteLine("Доступні категорії:");
            for (int i = 0; i < categoryCount; i++)
            {
                if (categoryActive[i]) Console.WriteLine($"  {categoryIds[i],3} — {categoryNames[i]}");
            }
            while (true)
            {
                int id = ReadInt("Код категорії зі списку: ", 1, int.MaxValue);
                int i = CategoryIndex(id);
                if (i == -1) Console.WriteLine("Помилка: такої категорії немає в довіднику.");
                else if (!categoryActive[i]) Console.WriteLine($"Помилка: категорія «{categoryNames[i]}» вимкнена.");
                else return id;
            }
        }

        // Код категорії за назвою; якщо такої немає — додає в довідник (для тестових записів)
        static int FindOrAddCategory(string name)//знайти або додати категорію
        {
            int i = FindCategoryByName(name);
            if (i == -1)
            {
                SaveCategory(name);
                i = categoryCount - 1;
            }
            return categoryIds[i];
        }

        // Пункт 6: зведена таблиця з підсумками по краях і вибором режиму
        static void ShowTableCategory()//показати таблицю категорій
        {
            if (categoryCount == 0) { Console.WriteLine("Довідник категорій порожній."); return; }
            if (count == 0) { Console.WriteLine("Записів поки немає."); return; }

            Console.WriteLine("1 — кількість товарів");
            Console.WriteLine("2 — сумарний залишок, шт.");
            bool sumStocks = ReadInt("Режим таблиці: ", 1, 2) == 2;
            Console.WriteLine();

            double[,] grid = BuildGrid(sumStocks);
            int rows = grid.GetLength(0);             // рядків = скільки категорій
            int cols = grid.GetLength(1);             // стовпців = скільки груп тварин
            int w = 9;                                // ширина стовпця

            Console.WriteLine(sumStocks ? "Сумарний залишок, шт.: категорія × тварина" : "Кількість товарів: категорія × тварина");
            Console.Write($"{"Категорія",-14}");
            for (int j = 0; j < cols; j++) Console.Write(animalGroups[j].PadLeft(w));
            Console.WriteLine("Разом".PadLeft(w + 2));
            Console.WriteLine(new string('-', 14 + w * cols + w + 2));

            double[] colTotals = new double[cols];    // підсумки стовпців — зовні, накопичуються через усю таблицю
            double sumOfRowTotals = 0;                // сума підсумків рядків — для перевірки

            for (int i = 0; i < rows; i++)
            {
                double rowTotal = 0;                  // підсумок рядка — ВСЕРЕДИНІ зовнішнього циклу
                Console.Write($"{FitText(categoryNames[i], 13)} ");
                for (int j = 0; j < cols; j++)
                {
                    Console.Write(grid[i, j].ToString("F0").PadLeft(w));
                    rowTotal += grid[i, j];
                    colTotals[j] += grid[i, j];
                }
                Console.WriteLine(rowTotal.ToString("F0").PadLeft(w + 2));
                sumOfRowTotals += rowTotal;
            }

            Console.WriteLine(new string('-', 14 + w * cols + w + 2));
            Console.Write($"{"Разом",-14}");
            double sumOfColTotals = 0;
            for (int j = 0; j < cols; j++)
            {
                Console.Write(colTotals[j].ToString("F0").PadLeft(w));
                sumOfColTotals += colTotals[j];
            }
            Console.WriteLine(sumOfColTotals.ToString("F0").PadLeft(w + 2));   // загальний підсумок у куті

            // перевірка правильності обходу
            Console.WriteLine();
            Console.WriteLine($"Сума підсумків рядків:   {sumOfRowTotals:F0}");
            Console.WriteLine($"Сума підсумків стовпців: {sumOfColTotals:F0}");
            Console.WriteLine(Math.Abs(sumOfRowTotals - sumOfColTotals) < 1e-6 ? "Перевірка: суми збіглися ✓" : "Перевірка: суми НЕ збіглися — помилка в обході!");
        }

        // ---------- Обробка рядків (лаба 13) ----------

        // Приводить текст до ладу: прибирає пробіли по краях і стискає подвійні пробіли всередині
        static string Normalize(string input)//привести до норми 
        {
            if (input == null) return "";             // ReadLine може повернути null
            string result = input.Trim();             // результат ОБОВ'ЯЗКОВО присвоюємо — рядок не змінюється сам
            while (result.Contains("  "))             // поки є два пробіли підряд
            {
                result = result.Replace("  ", " ");   // замінюємо два пробіли на один
            }
            return result;
        }

        // Підганяє текст під ширину стовпця: довгий обрізає з «…», короткий доповнює пробілами
        static string FitText(string value, int width)//підігнати текст
        {
            if (value.Length <= width) return value.PadRight(width);   // короткий — доповнюємо пробілами справа
            return value.Substring(0, width - 1) + "…";                // довгий — беремо width-1 символів і ставимо «…»
        }

        // Тварина або категорія: літери, пробіл, дефіс, апостроф; щонайменше 2 літери
        static bool LooksLikeName(string value)//схоже на ім'я / назву
        {
            int letters = 0;
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];                    // value[i] — це char, тому лапки одинарні
                if (char.IsLetter(c)) letters++;
                else if (c != ' ' && c != '-' && c != '\'') return false;   // цифра або інший символ — не підходить
            }
            return letters >= 2;
        }

        // Назва товару: ще й цифри, кома, крапка й лапки дозволені («Корм "Мур", 2в1»); щонайменше 2 літери
        static bool LooksLikeTitle(string value)//схоже на назву
        {
            int letters = 0;
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (char.IsLetter(c)) letters++;
                else if (!char.IsDigit(c) && c != ' ' && c != '-' && c != '\'' && c != ',' && c != '.' && c != '"') return false;
            }
            return letters >= 2;
        }

        // Артикул: 3–12 символів, тільки латинські літери, цифри й дефіс
        static bool LooksLikeArticle(string value)//схоже на артикул
        {
            if (value.Length < 3 || value.Length > 12) return false;
            for (int i = 0; i < value.Length; i++)
            {
                char c = char.ToUpper(value[i]);
                if (!(c >= 'A' && c <= 'Z') && !char.IsDigit(c) && c != '-') return false;
            }
            return true;
        }

        // Читає тварину або назву категорії, перепитує, поки не буде правильно
        static string ReadName(string prompt)//прочитати ім'я / назву
        {
            while (true)
            {
                string value = ReadText(prompt);      // ReadText вже робить Normalize
                if (value.Length > 30)
                    Console.WriteLine("Помилка: не більше 30 символів.");
                else if (!LooksLikeName(value))
                    Console.WriteLine("Помилка: тільки літери, пробіл, дефіс, апостроф; щонайменше 2 літери.");
                else
                    return value;
            }
        }

        // Чи підходить значення під запит: будь-де (IndexOf) або тільки з початку (StartsWith)
        static bool HasText(string value, string query, bool fromStart)//чи містить текст
        {
            if (fromStart) return value.StartsWith(query, StringComparison.OrdinalIgnoreCase);
            return value.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        // Пошук одразу по всіх текстових полях; показує, в якому полі знайшлося
        static void SearchAllFields()//шукати по всіх полях
        {
            Console.Write("Що шукати (артикул, назва, тварина, категорія): ");
            string query = Normalize(Console.ReadLine());
            if (query.Length == 0)
            {
                Console.WriteLine("Нічого шукати.");
                return;
            }

            Console.WriteLine("1 — будь-де в значенні");
            Console.WriteLine("2 — тільки з початку значення");
            bool fromStart = ReadInt("Режим: ", 1, 2) == 2;
            Console.WriteLine();

            int found = 0;
            for (int i = 0; i < count; i++)
            {
                string where = "";                    // сюди збираємо назви полів, де є збіг
                if (HasText(articles[i], query, fromStart)) where += "артикул, ";
                if (HasText(names[i], query, fromStart)) where += "назва, ";
                if (HasText(animals[i], query, fromStart)) where += "тварина, ";
                if (HasText(CategoryName(categoryCodes[i]), query, fromStart)) where += "категорія, ";

                if (where.Length > 0)                 // знайшлося хоч в одному полі
                {
                    if (found == 0) ShowTableTop();
                    PrintProduct(i);
                    Console.WriteLine($"       збіг у полі: {where.TrimEnd(',', ' ')}");   // прибираємо кому в кінці
                    found++;
                }
            }

            if (found == 0)
                Console.WriteLine($"За запитом «{query}» нічого не знайдено.");
            else
                Console.WriteLine($"Знайдено: {found}.");
        }

        // ---------- Коди символів, користувачі, вхід (лаба 14) ----------

        // Дослід: для рядка виводить кожен символ, його код і скільки байтів він займає в UTF-8
        static void ShowCodesChar()//показати коди символів
        {
            Console.Write("Введіть рядок: ");
            string text = Console.ReadLine();         // без Normalize — пробіли теж досліджуємо
            if (string.IsNullOrEmpty(text))
            {
                Console.WriteLine("Рядок порожній.");
                return;
            }
            Console.WriteLine($"{"Символ",8}{"Код",10}{"Байтів UTF-8",15}");
            Console.WriteLine(new string('-', 33));
            int symbols = 0;
            for (int i = 0; i < text.Length; i++)
            {
                string symbol = text[i].ToString();
                int code = text[i];                   // char автоматично перетворюється на число — свій код
                if (char.IsHighSurrogate(text[i]) && i + 1 < text.Length)
                {
                    symbol = text.Substring(i, 2);    // емодзі займає ДВА char — беремо обидва
                    code = char.ConvertToUtf32(text[i], text[i + 1]);
                    i++;                              // другу половину пропускаємо
                }
                int bytes = Encoding.UTF8.GetByteCount(symbol);
                string shown = symbol == " " ? "пробіл" : symbol;
                Console.WriteLine($"{shown,8}{code,10}{bytes,15}");
                symbols++;
            }
            Console.WriteLine(new string('-', 33));
            Console.WriteLine($"Символів: {symbols}, char у рядку: {text.Length}, байтів у UTF-8: {Encoding.UTF8.GetByteCount(text)}");
        }

        // Відбиток пароля: число, пораховане з кодів символів. Пароль у масивах не зберігається
        static int PasswordHash(string password)//хеш пароля
        {
            int hash = 7;
            for (int i = 0; i < password.Length; i++)
            {
                hash = hash * 31 + (int)password[i];  // множення на 31 — щоб «1234» і «4321» дали різні числа
            }
            return hash;
        }

        // Дослід: показує відбитки введених паролів (порожній Enter — кінець)
        static void ShowHash()//показати хеш
        {
            while (true)
            {
                Console.Write("Пароль (порожній Enter — кінець): ");
                string password = Console.ReadLine();
                if (string.IsNullOrEmpty(password)) return;
                Console.WriteLine($"  відбиток: {PasswordHash(password)}");
            }
        }

        // Логін: 3–20 символів, тільки латинські літери, цифри, «_» і «.» — без пробілів і «;»
        static bool LooksLikeLogin(string value)//схоже на логін
        {
            if (value.Length < 3 || value.Length > 20) return false;
            for (int i = 0; i < value.Length; i++)
            {
                char c = char.ToLower(value[i]);
                if (!(c >= 'a' && c <= 'z') && !char.IsDigit(c) && c != '_' && c != '.') return false;
            }
            return true;
        }

        // Записує користувача в усі масиви. Єдине місце, де заповнюються масиви користувачів
        static void SaveUser(string login, int hash, string fullName, string role)//зберегти користувача
        {
            userIds[userCount] = nextUserId;
            logins[userCount] = login;
            hashes[userCount] = hash;
            fullNames[userCount] = fullName;
            roles[userCount] = role;
            userActive[userCount] = true;
            userCount++;
            nextUserId++;
            hasChanges = true;
        }

        // Якщо користувачів немає — програма сама створює адміністратора, інакше увійти буде неможливо
        static void CreateFirstAdmin()//створити першого адміністратора
        {
            if (userCount > 0) return;
            SaveUser("admin", PasswordHash("admin"), "Адміністратор системи", "адміністратор");
            Console.WriteLine("Створено першого адміністратора: логін admin, пароль admin.");
            Console.WriteLine();
        }

        // Читає пароль, не показуючи його: замість літер друкує зірочки
        static string ReadPassword(string prompt)//прочитати пароль
        {
            Console.Write(prompt);
            string password = "";
            while (true)
            {
                ConsoleKeyInfo key = Console.ReadKey(true);      // true — клавішу НЕ показувати на екрані
                if (key.Key == ConsoleKey.Enter)
                {
                    Console.WriteLine();
                    return password;
                }
                if (key.Key == ConsoleKey.Backspace)
                {
                    if (password.Length > 0)
                    {
                        password = password.Substring(0, password.Length - 1);   // прибираємо останній символ
                        Console.Write("\b \b");                                  // стираємо зірочку з екрана
                    }
                    continue;
                }
                if (char.IsControl(key.KeyChar) || key.KeyChar == '\0') continue;   // стрілки, Tab, F1… — не символи пароля
                password += key.KeyChar;
                Console.Write("*");
            }
        }

        // Реєстрація: логін унікальний без урахування регістру, пароль від 4 символів, роль завжди «користувач»
        static bool Register()//зареєструвати користувача
        {
            if (userCount == UserCapacity)
            {
                Console.WriteLine("Більше користувачів додати не можна.");
                return false;
            }
            string login = ReadText("Логін (3–20 символів: латинські літери, цифри, «_», «.»): ");
            if (!LooksLikeLogin(login))                     // «;» у логіні ламав рядок у users.txt
            {
                Console.WriteLine("Логін має бути від 3 до 20 символів: латинські літери, цифри, «_» або «.».");
                return false;
            }
            for (int i = 0; i < userCount; i++)
            {
                if (logins[i].ToLower() == login.ToLower())     // olena і Olena — той самий логін
                {
                    Console.WriteLine("Такий логін уже зайнятий.");
                    return false;
                }
            }
            string password = ReadPassword("Пароль (від 4 символів): ");
            if (password.Length < 4)
            {
                Console.WriteLine("Пароль закороткий.");
                return false;
            }
            string fullName = ReadName("Прізвище та ім'я: ");
            SaveUser(login, PasswordHash(password), fullName, "користувач");   // роль НЕ питаємо
            Console.WriteLine($"Користувача {login} створено. Тепер можна увійти.");
            return true;
        }

        // Вхід: повертає індекс користувача або -1. Одне повідомлення на обидві помилки
        static int Login()//увійти
        {
            string login = ReadText("Логін: ");
            string password = ReadPassword("Пароль: ");
            int hash = PasswordHash(password);        // рахуємо відбиток введеного пароля
            for (int i = 0; i < userCount; i++)
            {
                if (logins[i].ToLower() == login.ToLower() && hashes[i] == hash && userActive[i])
                {
                    return i;
                }
            }
            Console.WriteLine("Неправильний логін або пароль.");
            return -1;
        }

        // Чи той, хто увійшов, — адміністратор
        static bool IsAdmin()//чи адміністратор
        {
            return currentUser != -1 && roles[currentUser] == "адміністратор";
        }

        // Перевірка прав усередині методу: не адмін — відмова. Сховати пункт меню — ще не заборона
        static bool CheckAdmin()//перевірка прав адміністратора
        {
            if (IsAdmin()) return true;
            Console.WriteLine("Ця дія доступна лише адміністратору.");
            return false;
        }

        // Зміна пароля: перевіряємо поточний за відбитком, новий питаємо двічі
        static void ChangePassword()//змінити пароль
        {
            string current = ReadPassword("Поточний пароль: ");
            if (PasswordHash(current) != hashes[currentUser])   // порівнюємо відбитки, а не паролі
            {
                Console.WriteLine("Поточний пароль неправильний.");
                return;
            }
            string newPassword = ReadPassword("Новий пароль (від 4 символів): ");
            if (newPassword.Length < 4)
            {
                Console.WriteLine("Пароль закороткий.");
                return;
            }
            string again = ReadPassword("Повторіть новий пароль: ");
            if (newPassword != again)
            {
                Console.WriteLine("Паролі не збіглися, пароль не змінено.");
                return;
            }
            hashes[currentUser] = PasswordHash(newPassword);
            hasChanges = true;
            Console.WriteLine("Пароль змінено.");
        }

        // ---------- Файли (лаба 15) ----------

        // Повний шлях до файлу даних: файли лежать у папці програми (bin\Debug\...), а не поруч із кодом
        static string PathTo(string name)//шлях до файлу
        {
            return Path.Combine(AppContext.BaseDirectory, name);   // Path.Combine сам ставить «\» між частинами
        }

        // Записує рядки у файл. Повертає false, якщо не вдалося (файл відкритий, немає прав)
        static bool WriteLinesToFile(string name, string[] lines)//записати рядки у файл
        {
            try
            {
                File.WriteAllLines(PathTo(name), lines, Encoding.UTF8);   // затирає старий вміст новим
                return true;
            }
            catch (IOException e)
            {
                Console.WriteLine($"Не вдалося зберегти {name}: {e.Message}");
            }
            catch (UnauthorizedAccessException e)
            {
                Console.WriteLine($"Не вдалося зберегти {name}: {e.Message}");
            }
            return false;
        }

        // Читає всі рядки файлу або null, якщо файлу немає чи він недоступний
        static string[] ReadLinesFromFile(string name)//прочитати рядки з файлу
        {
            string path = PathTo(name);
            if (!File.Exists(path))                   // перший запуск — файлу ще немає, це не помилка
            {
                Console.WriteLine($"Файл {name} не знайдено, починаємо з порожнього.");
                return null;
            }
            try
            {
                return File.ReadAllLines(path, Encoding.UTF8);
            }
            catch (IOException e)
            {
                Console.WriteLine($"Не вдалося прочитати {name}: {e.Message}");
            }
            catch (UnauthorizedAccessException e)
            {
                Console.WriteLine($"Не вдалося прочитати {name}: {e.Message}");
            }
            return null;
        }

        // Зберігає всі товари у products.txt: один рядок на товар, поля через «;»
        static bool SaveProducts()//зберегти товари
        {
            string[] lines = new string[count];       // розміром count, а не Capacity — без порожніх рядків
            for (int i = 0; i < count; i++)
            {
                lines[i] = ids[i] + ";"
                    + articles[i] + ";"
                    + names[i] + ";"
                    + animals[i] + ";"
                    + categoryCodes[i] + ";"
                    + weights[i].ToString(CultureInfo.InvariantCulture) + ";"   // з крапкою, а не комою
                    + prices[i].ToString(CultureInfo.InvariantCulture) + ";"
                    + stocks[i] + ";"
                    + expiryDays[i];
            }
            if (!WriteLinesToFile("products.txt", lines)) return false;
            Console.WriteLine($"Збережено товарів: {count}.");
            return true;
        }

        // Завантажує товари з products.txt. Битий рядок пропускаємо, а не падаємо
        static void LoadProducts()//завантажити товари
        {
            string[] lines = ReadLinesFromFile("products.txt");
            if (lines == null) return;

            count = 0;                                // обнуляємо сховище, інакше записи подвояться
            int bad = 0;                              // скільки битих рядків пропустили
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Trim().Length == 0) continue;   // порожній рядок (часто останній) — пропускаємо
                if (count == Capacity)
                {
                    Console.WriteLine("У файлі більше товарів, ніж уміщає сховище. Решту пропущено.");
                    break;
                }
                string[] parts = lines[i].Split(';');
                if (parts.Length != 9)                // неповний рядок — пропускаємо
                {
                    bad++;
                    continue;
                }
                // TryParse замість Parse: один зіпсований рядок не зламає все завантаження
                if (!int.TryParse(parts[0], out int id)
                    || !int.TryParse(parts[4], out int categoryCode)
                    || !double.TryParse(parts[5], NumberStyles.Float, CultureInfo.InvariantCulture, out double weight)
                    || !double.TryParse(parts[6], NumberStyles.Float, CultureInfo.InvariantCulture, out double price)
                    || !int.TryParse(parts[7], out int stock)
                    || !int.TryParse(parts[8], out int expiry))
                {
                    bad++;
                    continue;
                }
                ids[count] = id;
                articles[count] = parts[1];
                names[count] = parts[2];
                animals[count] = parts[3];
                categoryCodes[count] = categoryCode;
                weights[count] = weight;
                prices[count] = price;
                stocks[count] = stock;
                expiryDays[count] = expiry;
                count++;
            }

            nextId = 1;                               // наступний номер — більший за всі завантажені
            for (int i = 0; i < count; i++)
            {
                if (ids[i] >= nextId) nextId = ids[i] + 1;
            }

            Console.Write($"Завантажено товарів: {count}.");
            if (bad > 0) Console.Write($" Пропущено битих рядків: {bad}.");
            Console.WriteLine();
        }

        // Довідник категорій у categories.txt: код;назва;активна
        static bool SaveCategories()//зберегти категорії
        {
            string[] lines = new string[categoryCount];
            for (int i = 0; i < categoryCount; i++)
            {
                lines[i] = categoryIds[i] + ";" + categoryNames[i] + ";" + categoryActive[i];
            }
            if (!WriteLinesToFile("categories.txt", lines)) return false;
            Console.WriteLine($"Збережено категорій: {categoryCount}.");
            return true;
        }

        static void LoadCategories()//завантажити категорії
        {
            string[] lines = ReadLinesFromFile("categories.txt");
            if (lines == null) return;

            categoryCount = 0;
            int bad = 0;
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Trim().Length == 0) continue;
                if (categoryCount == CategoryCapacity) break;
                string[] parts = lines[i].Split(';');
                if (parts.Length != 3
                    || !int.TryParse(parts[0], out int id)
                    || !bool.TryParse(parts[2], out bool active))
                {
                    bad++;
                    continue;
                }
                categoryIds[categoryCount] = id;
                categoryNames[categoryCount] = parts[1];
                categoryActive[categoryCount] = active;
                categoryCount++;
            }
            nextCategoryId = 1;
            for (int i = 0; i < categoryCount; i++)
            {
                if (categoryIds[i] >= nextCategoryId) nextCategoryId = categoryIds[i] + 1;
            }
            Console.Write($"Завантажено категорій: {categoryCount}.");
            if (bad > 0) Console.Write($" Пропущено битих рядків: {bad}.");
            Console.WriteLine();
        }

        // Користувачі в users.txt: код;логін;відбиток;ім'я;роль;активний. Пароля у файлі немає — лише відбиток
        static bool SaveUsers()//зберегти користувачів
        {
            string[] lines = new string[userCount];
            for (int i = 0; i < userCount; i++)
            {
                lines[i] = userIds[i] + ";" + logins[i] + ";" + hashes[i] + ";"
                    + fullNames[i] + ";" + roles[i] + ";" + userActive[i];
            }
            if (!WriteLinesToFile("users.txt", lines)) return false;
            Console.WriteLine($"Збережено користувачів: {userCount}.");
            return true;
        }

        static void LoadUsers()//завантажити користувачів
        {
            string[] lines = ReadLinesFromFile("users.txt");
            if (lines == null) return;

            userCount = 0;
            int bad = 0;
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Trim().Length == 0) continue;
                if (userCount == UserCapacity) break;
                string[] parts = lines[i].Split(';');
                if (parts.Length != 6
                    || !int.TryParse(parts[0], out int id)
                    || !int.TryParse(parts[2], out int hash)
                    || !bool.TryParse(parts[5], out bool active))
                {
                    bad++;
                    continue;
                }
                userIds[userCount] = id;
                logins[userCount] = parts[1];
                hashes[userCount] = hash;
                fullNames[userCount] = parts[3];
                roles[userCount] = parts[4];
                userActive[userCount] = active;
                userCount++;
            }
            nextUserId = 1;
            for (int i = 0; i < userCount; i++)
            {
                if (userIds[i] >= nextUserId) nextUserId = userIds[i] + 1;
            }
            Console.Write($"Завантажено користувачів: {userCount}.");
            if (bad > 0) Console.Write($" Пропущено битих рядків: {bad}.");
            Console.WriteLine();
        }

        // Зберегти все одним викликом
        static void SaveAll()
        {
            bool ok = SaveCategories() & SaveProducts() & SaveUsers();   // одинарне & — виконуються всі три, навіть якщо один не вдався
            if (ok) hasChanges = false;               // зміни збережені
        }

        // Завантажити все. Порядок важливий: спершу довідник, потім товари, які на нього посилаються
        static void LoadAll()
        {
            LoadCategories();
            LoadProducts();
            LoadUsers();
            hasChanges = false;
        }

        // ---------- CSV (лаба 16) ----------

        // Готує значення для CSV: якщо в ньому є роздільник, лапки чи перенос — бере в лапки
        static string Escape(string value)//підготовка значення для CSV
        {
            if (value == null) return "";
            bool needQuotes = value.Contains(Separator)
                || value.Contains("\"")
                || value.Contains("\n");
            if (!needQuotes) return value;
            return "\"" + value.Replace("\"", "\"\"") + "\"";   // СПЕРШУ подвоюємо лапки, ПОТІМ огортаємо
        }

        // Експорт усіх товарів у products.csv: заголовок + один рядок на товар
        static void ExportCsv()
        {
            string path = PathTo("products.csv");
            string[] lines = new string[count + 1];   // +1 — рядок під заголовок
            lines[0] = string.Join(Separator,
                "Номер", "Артикул", "Назва", "Тварина", "Категорія", "Вага", "Ціна", "Залишок", "Термін");
            for (int i = 0; i < count; i++)
            {
                lines[i + 1] = string.Join(Separator,
                    ids[i].ToString(),
                    Escape(articles[i]),
                    Escape(names[i]),
                    Escape(animals[i]),
                    Escape(CategoryName(categoryCodes[i])),                      // назва категорії, а не код — щоб людині було зрозуміло
                    weights[i].ToString("0.###", CultureInfo.InvariantCulture),  // з крапкою
                    prices[i].ToString("F2", CultureInfo.InvariantCulture),
                    stocks[i].ToString(),
                    expiryDays[i].ToString());
            }
            try
            {
                File.WriteAllLines(path, lines, Encoding.UTF8);
                Console.WriteLine($"Вивантажено товарів: {count}");
                Console.WriteLine($"Файл: {path}");
            }
            catch (UnauthorizedAccessException)
            {
                Console.WriteLine("Немає прав на запис у цю папку або файл лише для читання.");
            }
            catch (IOException e)
            {
                Console.WriteLine($"Не вдалося записати: {e.Message}");
                Console.WriteLine("Можливо, файл відкритий в Excel — закрийте його і спробуйте ще раз.");
            }
        }

        // Ділить рядок CSV на поля з урахуванням лапок: кома всередині "..." — не роздільник
        static string[] SplitCsvLine(string line)//розділити рядок CSV
        {
            // перший прохід — рахуємо, скільки полів, щоб створити масив потрібного розміру
            int fields = 1;
            bool inQuotes = false;
            for (int i = 0; i < line.Length; i++)
            {
                if (line[i] == '"') inQuotes = !inQuotes;
                else if (line[i] == Separator && !inQuotes) fields++;
            }

            // другий прохід — збираємо поля
            string[] parts = new string[fields];
            int k = 0;
            string current = "";
            inQuotes = false;
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (c == '"')
                {
                    if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                    {
                        current += '"';               // "" всередині лапок — це одна лапка
                        i++;
                    }
                    else inQuotes = !inQuotes;        // відкрили або закрили лапки
                }
                else if (c == Separator && !inQuotes)
                {
                    parts[k] = current;               // поле закінчилось
                    k++;
                    current = "";
                }
                else current += c;
            }
            parts[k] = current;                       // останнє поле
            return parts;
        }

        // Читає файл. Кожен виняток — окремою гілкою зі своїм повідомленням. Повертає null, якщо не вдалося
        static string[] ReadCsvLines(string path)
        {
            try
            {
                return File.ReadAllLines(path, Encoding.UTF8);
            }
            catch (FileNotFoundException)             // конкретні винятки — ПЕРЕД IOException
            {
                Console.WriteLine($"Файл не знайдено: {path}");
                Console.WriteLine("Спершу зробіть експорт або покладіть файл products.csv у папку програми.");
            }
            catch (DirectoryNotFoundException)
            {
                Console.WriteLine("Папку з файлом не знайдено.");
            }
            catch (UnauthorizedAccessException)
            {
                Console.WriteLine("Немає прав на читання цього файлу.");
            }
            catch (IOException e)                     // загальніший — останнім
            {
                Console.WriteLine($"Файл зайнятий іншою програмою: {e.Message}");
                Console.WriteLine("Можливо, він відкритий в Excel — закрийте його.");
            }
            return null;
        }

        // Імпорт із products.csv: користувач обирає «додати» чи «замінити»; битий рядок пропускаємо і пояснюємо чому
        static void ImportCsv()
        {
            Console.WriteLine("1 — додати прочитане до наявних товарів");
            Console.WriteLine("2 — замінити ним усе сховище");
            bool replace = ReadInt("Режим імпорту: ", 1, 2) == 2;

            string[] lines = ReadCsvLines(PathTo("products.csv"));
            if (lines == null) return;                // файл не прочитано — сховище НЕ чіпаємо

            if (replace)
            {
                count = 0;                            // чистимо тільки ПІСЛЯ того, як файл успішно прочитано
                nextId = 1;
                hasChanges = true;
            }

            string[] rejected = new string[lines.Length];  // причини відкинутих рядків
            int rejectedCount = 0;
            int read = 0, accepted = 0, overflow = 0;

            for (int i = 0; i < lines.Length; i++)
            {
                int number = i + 1;                   // номер рядка у файлі — для звіту
                if (lines[i].Trim().Length == 0) continue;   // порожні рядки пропускаємо
                string[] parts = SplitCsvLine(lines[i]);
                if (i == 0 && !int.TryParse(parts[0], out _)) continue;   // перше поле не число — це заголовок

                read++;
                if (parts.Length != 9)
                {
                    rejected[rejectedCount++] = $"рядок {number}: полів {parts.Length} замість 9";
                    continue;
                }

                string article = parts[1].Trim().ToUpper();
                string name = Normalize(parts[2]);
                string animal = Normalize(parts[3]);
                string category = Normalize(parts[4]);
                bool okWeight = double.TryParse(parts[5], NumberStyles.Float, CultureInfo.InvariantCulture, out double weight);
                bool okPrice = double.TryParse(parts[6], NumberStyles.Float, CultureInfo.InvariantCulture, out double price);
                bool okStock = int.TryParse(parts[7], out int stock);
                bool okExpiry = int.TryParse(parts[8], out int expiry);
                int categoryIndex = FindCategoryByName(category);

                string reason = "";                   // порожньо — рядок добрий
                if (!LooksLikeArticle(article)) reason = $"артикул «{article}» некоректний";
                else if (FindProductByArticle(article) != -1) reason = $"артикул «{article}» уже є в сховищі";
                else if (name.Length > 60 || !LooksLikeTitle(name)) reason = $"назва «{name}» некоректна";
                else if (!LooksLikeName(animal)) reason = $"тварина «{animal}» некоректна";
                else if (categoryIndex == -1) reason = $"категорії «{category}» немає в довіднику";
                else if (!categoryActive[categoryIndex]) reason = $"категорія «{category}» вимкнена";   // вимкнену не пропонуємо — і не імпортуємо
                else if (!okWeight) reason = $"«{parts[5]}» не є числом (вага)";
                else if (weight <= 0 || weight > 1000) reason = $"вага {weight} поза межами 0–1000";
                else if (!okPrice || price <= 0) reason = $"ціна «{parts[6]}» некоректна";
                else if (!okStock || stock < 0) reason = $"залишок «{parts[7]}» некоректний";
                else if (!okExpiry || expiry < 0 || expiry > 3650) reason = $"термін «{parts[8]}» некоректний";

                if (reason != "")
                {
                    rejected[rejectedCount++] = $"рядок {number}: {reason}";
                    continue;
                }
                if (count == Capacity)                // сховище повне — рахуємо, скільки не влізло
                {
                    overflow++;
                    continue;
                }
                SaveProducts(article, name, animal, categoryIds[categoryIndex], weight, price, stock, expiry);
                accepted++;
            }

            // звіт про імпорт
            Console.WriteLine();
            Console.WriteLine($"Прочитано рядків: {read}");
            Console.WriteLine($"Прийнято:         {accepted}");
            Console.WriteLine($"Відкинуто:        {rejectedCount}");
            for (int i = 0; i < rejectedCount; i++)
            {
                Console.WriteLine($"  {rejected[i]}");
            }
            if (overflow > 0)
                Console.WriteLine($"Не вмістилося (сховище заповнене, місткість {Capacity}): {overflow}");
            Console.WriteLine($"Усього товарів у сховищі: {count}");
        }

        // Пункт 9: підменю CSV
        static void CsvMenu()
        {
            if (!CheckAdmin()) return;
            Console.WriteLine("1 — експорт у CSV");
            Console.WriteLine("2 — імпорт із CSV");
            int action = ReadInt("Дія: ", 1, 2);
            Console.WriteLine();
            if (action == 1) ExportCsv();
            else ImportCsv();
        }
    }
}