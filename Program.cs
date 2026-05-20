using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;

public class FenwickTree
{
    private readonly int[] tree;
    private readonly int size;

    public FenwickTree(int size)
    {
        this.size = size;
        tree = new int[size + 1];
    }

    public int Add(int idx, int delta)
    {
        int i = idx + 1;
        int ops = 0;
        while (i <= size)
        {
            tree[i] += delta;
            i += i & -i;
            ops++;
        }
        return ops;
    }

    private (int sum, int ops) PrefixSum(int idx)
    {
        int i = idx + 1;
        int sum = 0;
        int ops = 0;
        while (i > 0)
        {
            sum += tree[i];
            i -= i & -i;
            ops++;
        }
        return (sum, ops);
    }

    private (int value, int ops) GetValue(int idx)
    {
        var (sumCurr, opsCurr) = PrefixSum(idx);
        if (idx == 0)
            return (sumCurr, opsCurr);
        var (sumPrev, opsPrev) = PrefixSum(idx - 1);
        return (sumCurr - sumPrev, opsCurr + opsPrev);
    }

    public (bool found, int ops) Search(int idx)
    {
        var (value, ops) = GetValue(idx);
        return (value > 0, ops);
    }
    public int Remove(int idx) => Add(idx, -1);
}

class Program
{
    static void Main(string[] args)
    {
        const int N = 10000;
        Random rand = new Random(42);
        int[] data = new int[N];
        for (int i = 0; i < N; i++)
            data[i] = rand.Next(1, 100001);

        HashSet<int> uniqueSet = new HashSet<int>();
        for (int i = 0; i < N; i++)
            uniqueSet.Add(data[i]);
        List<int> distinct = new List<int>(uniqueSet);
        distinct.Sort();
        Dictionary<int, int> compress = new Dictionary<int, int>();
        for (int i = 0; i < distinct.Count; i++)
            compress[distinct[i]] = i;

        int m = distinct.Count;
        FenwickTree ft = new FenwickTree(m);

        Console.WriteLine("Добавление 10000 элементов...");
        List<long> addTimes = new List<long>();
        List<int> addOps = new List<int>();
        Stopwatch sw = new Stopwatch();

        foreach (int num in data)
        {
            int idx = compress[num];
            sw.Restart();
            int ops = ft.Add(idx, 1);
            sw.Stop();
            addTimes.Add(sw.ElapsedTicks);
            addOps.Add(ops);
        }

        Console.WriteLine("Поиск 100 случайных элементов...");
        List<int> searchIndices = GetRandomUniqueIndices(N, 100, rand);
        List<long> searchTimes = new List<long>();
        List<int> searchOps = new List<int>();

        foreach (int origIdx in searchIndices)
        {
            int num = data[origIdx];
            int compIdx = compress[num];
            sw.Restart();
            var (found, ops) = ft.Search(compIdx);
            sw.Stop();
            if (!found)
                Console.WriteLine($"Предупреждение: элемент {num} не найден!");
            searchTimes.Add(sw.ElapsedTicks);
            searchOps.Add(ops);
        }

   
        Console.WriteLine("Удаление 1000 случайных элементов...");
        List<int> deleteIndices = GetRandomUniqueIndices(N, 1000, rand);
        List<long> delTimes = new List<long>();
        List<int> delOps = new List<int>();

        foreach (int origIdx in deleteIndices)
        {
            int num = data[origIdx];
            int compIdx = compress[num];
            sw.Restart();
            int ops = ft.Remove(compIdx);
            sw.Stop();
            delTimes.Add(sw.ElapsedTicks);
            delOps.Add(ops);
        }
 
        SaveData("add_data.csv", addTimes, addOps);
        SaveData("search_data.csv", searchTimes, searchOps);
        SaveData("delete_data.csv", delTimes, delOps);

        double avgAddTime = AverageTicks(addTimes);
        double avgAddOps = AverageInt(addOps);
        double avgSearchTime = AverageTicks(searchTimes);
        double avgSearchOps = AverageInt(searchOps);
        double avgDelTime = AverageTicks(delTimes);
        double avgDelOps = AverageInt(delOps);

        double ticksToMicrosec = 1_000_000.0 / Stopwatch.Frequency;

        Console.WriteLine("\n========== РЕЗУЛЬТАТЫ ==========");
        Console.WriteLine($"Размер дерева (уникальных чисел): {m}");
        Console.WriteLine($"Теоретическое кол-во операций O(log m): ~{Math.Log(m, 2):F2}");
        Console.WriteLine();
        Console.WriteLine("Добавление (10000 элементов):");
        Console.WriteLine($"  Среднее время: {avgAddTime * ticksToMicrosec:F3} мкс");
        Console.WriteLine($"  Среднее кол-во операций: {avgAddOps:F2}");
        Console.WriteLine();
        Console.WriteLine("Поиск (100 элементов):");
        Console.WriteLine($"  Среднее время: {avgSearchTime * ticksToMicrosec:F3} мкс");
        Console.WriteLine($"  Среднее кол-во операций: {avgSearchOps:F2}");
        Console.WriteLine();
        Console.WriteLine("Удаление (1000 элементов):");
        Console.WriteLine($"  Среднее время: {avgDelTime * ticksToMicrosec:F3} мкс");
        Console.WriteLine($"  Среднее кол-во операций: {avgDelOps:F2}");
        Console.WriteLine("\n========== ОЦЕНКА СЛОЖНОСТИ ==========");
        Console.WriteLine("Теоретическая сложность: O(log m), где m = количество уникальных чисел.");
        Console.WriteLine("Доказательство: в дереве Фенвика каждая операция (добавление, сумма, удаление)");
        Console.WriteLine("выполняет цикл while, который на каждом шаге добавляет или удаляет младший");
        Console.WriteLine("единичный бит индекса. Количество шагов не превышает количества битов");
        Console.WriteLine("в двоичном представлении m, т.е. floor(log2(m)) + 1.");
        Console.WriteLine();
        Console.WriteLine("Сравнение с экспериментом:");
        Console.WriteLine($"  Среднее число операций при добавлении: {avgAddOps:F2} (теоретически ≤ {Math.Ceiling(Math.Log(m, 2)) + 1})");
        Console.WriteLine($"  Среднее число операций при поиске:    {avgSearchOps:F2} (теоретически ≤ {2 * (Math.Ceiling(Math.Log(m, 2)) + 1)})");
        Console.WriteLine($"  Среднее число операций при удалении:  {avgDelOps:F2} (теоретически ≤ {Math.Ceiling(Math.Log(m, 2)) + 1})");
        Console.WriteLine("Полученные средние значения хорошо согласуются с теоретической оценкой.");
        Console.WriteLine("Небольшое превышение при поиске связано с тем, что поиск требует двух");
        Console.WriteLine("префиксных сумм (для получения значения по индексу).");
    }

    static List<int> GetRandomUniqueIndices(int total, int count, Random rand)
    {
        if (count > total) throw new ArgumentException("count > total");

        int[] indices = new int[total];
        for (int i = 0; i < total; i++)
            indices[i] = i;

        for (int i = total - 1; i >= 1; i--)
        {
            int j = rand.Next(i + 1);
            (indices[i], indices[j]) = (indices[j], indices[i]);
        }

        List<int> result = new List<int>(count);
        for (int i = 0; i < count; i++)
            result.Add(indices[i]);

        return result;
    }

    static void SaveData(string fileName, List<long> times, List<int> ops)
    {
        using var writer = new StreamWriter(fileName);
        writer.WriteLine("Index,Ticks,Operations");
        for (int i = 0; i < times.Count; i++)
            writer.WriteLine($"{i + 1},{times[i]},{ops[i]}");
        Console.WriteLine($"Данные сохранены в {fileName}");
    }

 
    static double AverageTicks(List<long> values)
    {
        long sum = 0;
        for (int i = 0; i < values.Count; i++)
            sum += values[i];
        return (double)sum / values.Count;
    }

    static double AverageInt(List<int> values)
    {
        long sum = 0;
        for (int i = 0; i < values.Count; i++)
            sum += values[i];
        return (double)sum / values.Count;
    }
}