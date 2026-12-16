using System;
using System.Text;

namespace PetShop
{
    internal class Program
    {
        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.InputEncoding = Encoding.UTF8;    // щоб правильно читалися українські літери
            bool running = true;                      // поки true — меню крутиться

            while (running)
            {
                Console.WriteLine("=== Зоомагазин ===");
                Console.WriteLine("1 — довідка");
                Console.WriteLine("2 — таблиця вартості корму за вагою");
                Console.WriteLine("3 — продажі за категоріями й днями тижня");
                Console.WriteLine("0 — вихід");
                Console.Write("Ваш вибір: ");
                string choice = Console.ReadLine();   // читаємо рядок, а не int — тоді Enter і літери не валять програму
                Console.WriteLine();

                switch (choice)
                {
                    case "1":
                        ShowAbout();
                        Pause();
                        break;
                    case "2":
                        Console.WriteLine("Поки не зроблено.");
                        Pause();
                        break;
                    case "3":
                        Console.WriteLine("Поки не зроблено.");
                        Pause();
                        break;
                    case "0":
                        running = false;              // саме це завершує цикл, а не break
                        Console.WriteLine("До побачення.");
                        break;
                    default:
                        Console.WriteLine("Немає такого пункту. Спробуйте ще раз.");
                        Pause();
                        break;
                }
            }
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
    }
}