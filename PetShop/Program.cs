using System;
using System.Globalization;
using System.Text;

namespace PetShop
{
    internal class Program
    {
        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.InputEncoding = Encoding.UTF8;    // щоб правильно читалися українські літери

            const int Capacity = 100;                 // місткість масиву
            double[] prices = new double[Capacity];   // ціни товарів — живуть у Main, у методи передаються параметром
            int count = 0;                            // скільки цін уже введено
            bool running = true;                      // поки true — меню крутиться

            while (running)
            {
                ShowMenu();
                string choice = Console.ReadLine();   // пункт меню читаємо рядком — Enter і літери не валять програму
                Console.WriteLine();

                switch (choice)
                {
                    case "1": ShowAbout(); Pause(); break;
                    case "2": RunPriceTable(); Pause(); break;
                    case "3": RunSalesTable(); Pause(); break;
                    case "4":
                        // введення збирається тут, у Main, а в метод іде параметром
                        double price = ReadDouble("Ціна товару, грн: ", 0.01, 100000);
                        int before = count;
                        AddValue(prices, ref count, price, Capacity);
                        Console.WriteLine($"Лічильник у Main: було {before}, стало {count}.");
                        Pause();
                        break;
                    case "5": PrintValues(prices, count); Pause(); break;
                    case "6": ShowStatistics(prices, count); Pause(); break;
                    case "7":
                        PrintValues(prices, count);
                        int number = ReadInt("Номер ціни для видалення: ", 1, Capacity);
                        RemoveAt(prices, ref count, number - 1);   // номер для людини з 1, індекс з 0
                        Pause();
                        break;
                    case "8": RunExperiment(); Pause(); break;
                    case "0": running = false; Console.WriteLine("До побачення."); break;
                    default: Console.WriteLine("Немає такого пункту. Спробуйте ще раз."); Pause(); break;
                }
            }
        }

        // Виводить головне меню
        static void ShowMenu()
        {
            Console.WriteLine("=== Зоомагазин ===");
            Console.WriteLine("1 — довідка");
            Console.WriteLine("2 — таблиця вартості корму за вагою");
            Console.WriteLine("3 — продажі за категоріями й днями тижня");
            Console.WriteLine("4 — додати ціну товару");
            Console.WriteLine("5 — показати всі ціни");
            Console.WriteLine("6 — статистика цін");
            Console.WriteLine("7 — видалити ціну за номером");
            Console.WriteLine("8 — дослід: значимий і посилальний тип");
            Console.WriteLine("0 — вихід");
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
            Console.WriteLine($"  {"залишок",-28}string");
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
        static double GetDiscount(double weight)
        {
            if (weight >= 5) return 0.10;
            if (weight >= 3) return 0.05;
            return 0;
        }

        // Повертає вартість корму з урахуванням знижки (нічого не виводить)
        static double CalculateCost(double weight, double pricePerKg)
        {
            return weight * pricePerKg * (1 - GetDiscount(weight));
        }

        // Пункт 2: питає межі й крок, потім будує таблицю
        static void RunPriceTable()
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
        static int GetSold(int row, int col)
        {
            return (row * 7 + col * 3) % 9 + 2;
        }

        // Пункт 3: питає розміри таблиці, потім будує її
        static void RunSalesTable()
        {
            string[] categories = { "Корм", "Ласощі", "Іграшки", "Аксесуари", "Гігієна", "Ветпрепарати" };
            string[] days = { "Пн", "Вт", "Ср", "Чт", "Пт", "Сб", "Нд" };

            int rows = ReadInt($"Скільки категорій показати (1–{categories.Length}): ", 1, categories.Length);
            int cols = ReadInt($"Скільки днів показати (1–{days.Length}): ", 1, days.Length);
            Console.WriteLine();
            ShowSalesTable(categories, days, rows, cols);
        }

        // Таблиця з двома входами: рядки — категорії, стовпці — дні тижня; праворуч і знизу — підсумки
        static void ShowSalesTable(string[] categories, string[] days, int rows, int cols)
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

        // ---------- Робота з масивом цін (лаба 9) ----------

        // Додає значення в кінець масиву; лічильник іде з ref, бо метод його змінює
        static void AddValue(double[] values, ref int count, double newValue, int capacity)
        {
            if (count == capacity)
            {
                Console.WriteLine("Місця більше немає.");
                return;
            }
            values[count] = newValue;                 // записуємо в першу вільну комірку
            count++;
            Console.WriteLine($"Ціну {newValue:F2} грн додано під номером {count}.");
        }

        // Виводить масив до count таблицею з номерами (нічого не питає з клавіатури)
        static void PrintValues(double[] values, int count)
        {
            if (count == 0)
            {
                Console.WriteLine("Цін поки немає.");
                return;
            }
            Console.WriteLine($"{"№",4}{"Ціна, грн",14}");
            Console.WriteLine(new string('-', 18));
            for (int i = 0; i < count; i++)           // до count, а не до values.Length
            {
                Console.WriteLine($"{i + 1,4}{values[i],14:F2}");
            }
            Console.WriteLine($"Записів: {count}.");
        }

        // Сума й середнє — через два out-параметри
        static void Statistics(double[] values, int count, out double sum, out double average)
        {
            sum = 0;                                  // лічильник підсумку — до циклу
            for (int i = 0; i < count; i++)
            {
                sum += values[i];
            }
            average = count > 0 ? sum / count : 0;    // без перевірки порожній набір дав би NaN
        }

        // Найбільше значення та його індекс — через out; для порожнього набору index = -1
        static void FindMax(double[] values, int count, out double max, out int index)
        {
            if (count == 0)
            {
                max = 0;
                index = -1;                           // -1 означає «нічого не знайдено»
                return;
            }
            max = values[0];
            index = 0;
            for (int i = 1; i < count; i++)
            {
                if (values[i] > max)
                {
                    max = values[i];
                    index = i;
                }
            }
        }

        // Пункт 6: виводить статистику, отриману з Statistics і FindMax
        static void ShowStatistics(double[] values, int count)
        {
            if (count == 0)
            {
                Console.WriteLine("Цін поки немає — статистику рахувати нема з чого.");
                return;
            }
            Statistics(values, count, out double sum, out double average);
            FindMax(values, count, out double max, out int index);
            Console.WriteLine($"Кількість цін:   {count}");
            Console.WriteLine($"Сума:            {sum:F2} грн");
            Console.WriteLine($"Середня ціна:    {average:F2} грн");
            Console.WriteLine($"Найдорожчий:     {max:F2} грн (номер {index + 1})");
        }

        // Видаляє елемент з індексом index, зсуваючи решту вліво, і зменшує лічильник
        static void RemoveAt(double[] values, ref int count, int index)
        {
            if (index < 0 || index >= count)
            {
                Console.WriteLine("Немає ціни з таким номером. Нічого не змінено.");
                return;
            }
            double removed = values[index];
            for (int i = index; i < count - 1; i++)   // кожен наступний стає на місце попереднього
            {
                values[i] = values[i + 1];
            }
            count--;
            values[count] = 0;                        // звільнене місце в кінці обнуляємо
            Console.WriteLine($"Ціну {removed:F2} грн видалено. Залишилось записів: {count}.");
        }

        // ---------- Дослід: значимий і посилальний тип ----------

        // Намагається змінити int-параметр без ref — змінюється тільки копія
        static void TryChangeNumber(int number)
        {
            number = 999;
        }

        // Змінює елемент масиву — масив посилальний, тому зміна видна ззовні
        static void ChangeFirstElement(double[] values)
        {
            values[0] = 999;
        }

        // Пункт 8: показує значення до й після виклику обох методів (на окремих даних)
        static void RunExperiment()
        {
            int number = 5;
            double[] demo = { 100, 200, 300 };

            Console.WriteLine("1) int без ref:");
            Console.WriteLine($"   до виклику:    number = {number}");
            TryChangeNumber(number);
            Console.WriteLine($"   після виклику: number = {number}   — не змінилось, метод змінив копію");
            Console.WriteLine();
            Console.WriteLine("2) елемент масиву:");
            Console.WriteLine($"   до виклику:    demo[0] = {demo[0]}");
            ChangeFirstElement(demo);
            Console.WriteLine($"   після виклику: demo[0] = {demo[0]}   — змінилось, метод отримав посилання на той самий масив");
        }
    }
}