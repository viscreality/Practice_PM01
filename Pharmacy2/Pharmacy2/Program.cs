using System;
using System.Diagnostics;

class Program
{
    static void Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        Console.WriteLine("=== Аптека: продажа препаратов ===");

        string[] names = { "Нурофен", "Амоксиклав", "Супрастин" };
        double[] prices = { 320, 540, 210 };
        int[] stock = { 10, 5, 15 };
        bool[] needRecipe = { false, true, false };

        Sell(names, prices, stock, needRecipe, 1, 2, false, false);
        Sell(names, prices, stock, needRecipe, 1, 2, true, true);
        Sell(names, prices, stock, needRecipe, 0, 1, false, true);

        Console.WriteLine("\n=== Сравнение поиска по коду товара ===");
        int[] codes = new int[1000000];
        for (int i = 0; i < codes.Length; i++)
        {
            codes[i] = i + 1;
        }

        int searchCode = 950000;
        Stopwatch timer = new Stopwatch();

        timer.Start();
        int res1 = LinearSearch(codes, searchCode);
        timer.Stop();
        Console.WriteLine("Обычный поиск: позиция " + res1 + ", время: " + timer.Elapsed.TotalMilliseconds + " мс");

        timer.Restart();
        int res2 = BinarySearch(codes, searchCode);
        timer.Stop();
        Console.WriteLine("Бинарный поиск: позиция " + res2 + ", время: " + timer.Elapsed.TotalMilliseconds + " мс");

        Console.ReadKey();
    }

    static void Sell(string[] names, double[] prices, int[] stock, bool[] needRecipe,
                     int id, int count, bool hasRecipe, bool hasCard)
    {
        if (stock[id] < count)
        {
            Console.WriteLine("Ошибка: не хватает товара " + names[id]);
            return;
        }

        if (needRecipe[id] == true && hasRecipe == false)
        {
            Console.WriteLine("Отказ: для препарата " + names[id] + " нужен рецепт");
            return;
        }

        double sum = prices[id] * count;
        if (hasCard == true)
        {
            sum = sum * 0.9;
        }

        stock[id] = stock[id] - count;
        Console.WriteLine("Продано: " + names[id] + ", сумма: " + sum + " руб. Остаток: " + stock[id]);
    }

    static int LinearSearch(int[] arr, int target)
    {
        for (int i = 0; i < arr.Length; i++)
        {
            if (arr[i] == target)
                return i;
        }
        return -1;
    }

    static int BinarySearch(int[] arr, int target)
    {
        int left = 0;
        int right = arr.Length - 1;

        while (left <= right)
        {
            int mid = (left + right) / 2;
            if (arr[mid] == target)
                return mid;
            if (arr[mid] < target)
                left = mid + 1;
            else
                right = mid - 1;
        }
        return -1;
    }
}
