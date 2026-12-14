using System;
using System.Collections.Generic;
using System.Globalization;

public class InvalidDeliveryDataException : Exception
{
    public InvalidDeliveryDataException() { }

    public InvalidDeliveryDataException(string message) : base(message) { }

    public InvalidDeliveryDataException(string message, Exception inner) : base(message, inner) { }
}

public abstract class DeliveryMethod : IComparable<DeliveryMethod>
{
    private string _name = string.Empty;
    private double _ratePerKg;

    public string Name
    {
        get => _name;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new InvalidDeliveryDataException("Назва способу доставки не може бути порожньою.");
            }
            _name = value.Trim();
        }
    }

    public double RatePerKg
    {
        get => _ratePerKg;
        set
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value < 0)
            {
                throw new InvalidDeliveryDataException("Ставка за кг не може бути від'ємною.");
            }
            _ratePerKg = value;
        }
    }

    // Орієнтовна вартість для 1 кг — природний критерій порівняння для сортування довідника
    public double ReferenceCost => CalculateCost(1.0);

    protected DeliveryMethod(string name, double ratePerKg)
    {
        Name = name;
        RatePerKg = ratePerKg;
    }

    public abstract double CalculateCost(double weightKg);

    public virtual string GetInfo() =>
        $"{Name} | Тариф: {RatePerKg:F2} грн/кг | Орієнтир (1 кг): {ReferenceCost:F2} грн";

    public int CompareTo(DeliveryMethod? other)
    {
        if (other is null) return 1;
        return ReferenceCost.CompareTo(other.ReferenceCost);
    }
}

public class StandardDelivery : DeliveryMethod
{
    public StandardDelivery(string name, double ratePerKg) : base(name, ratePerKg) { }

    public override double CalculateCost(double weightKg)
    {
        if (double.IsNaN(weightKg) || double.IsInfinity(weightKg) || weightKg < 0)
        {
            throw new InvalidDeliveryDataException("Вага посилки не може бути від'ємною.");
        }
        return weightKg * RatePerKg;
    }

    public override string GetInfo() =>
        $"[Стандартна] {Name} | Ставка: {RatePerKg:F2} грн/кг | Надбавок немає | 1 кг: {ReferenceCost:F2} грн";
}

public class ExpressDelivery : DeliveryMethod
{
    private double _speedMultiplier;
    private double _surcharge;

    public double SpeedMultiplier
    {
        get => _speedMultiplier;
        set
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value <= 0)
            {
                throw new InvalidDeliveryDataException("Коефіцієнт швидкості має бути більшим за нуль.");
            }
            _speedMultiplier = value;
        }
    }

    public double Surcharge
    {
        get => _surcharge;
        set
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value < 0)
            {
                throw new InvalidDeliveryDataException("Фіксована надбавка не може бути від'ємною.");
            }
            _surcharge = value;
        }
    }

    public ExpressDelivery(string name, double ratePerKg, double speedMultiplier, double surcharge)
        : base(name, ratePerKg)
    {
        SpeedMultiplier = speedMultiplier;
        Surcharge = surcharge;
    }

    public override double CalculateCost(double weightKg)
    {
        if (double.IsNaN(weightKg) || double.IsInfinity(weightKg) || weightKg < 0)
        {
            throw new InvalidDeliveryDataException("Вага посилки не може бути від'ємною.");
        }
        return weightKg * RatePerKg * SpeedMultiplier + Surcharge;
    }

    public override string GetInfo() =>
        $"[Експрес] {Name} | Ставка: {RatePerKg:F2} грн/кг | x{SpeedMultiplier:F2} + {Surcharge:F2} грн | 1 кг: {ReferenceCost:F2} грн";
}

class Program
{
    static void Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;

        List<DeliveryMethod> methods = new List<DeliveryMethod>
        {
            new StandardDelivery("Укрпошта Стандарт", 35.0),
            new StandardDelivery("Нова Пошта Базова", 50.0),
            new ExpressDelivery("Нова Пошта Експрес", 60.0, 1.5, 45.0)
        };

        bool isRunning = true;
        while (isRunning)
        {
            Console.WriteLine("\n=== СПОСОБИ ДОСТАВКИ ЗАМОВЛЕНЬ (ВАРІАНТ 2) ===");
            Console.WriteLine("1. Вихід");
            Console.WriteLine("2. Додати спосіб доставки до довідника");
            Console.WriteLine("3. Розрахувати вартість доставки");
            Console.WriteLine("4. Показати всі додані способи доставки довідника");
            Console.WriteLine("5. Відсортувати способи доставки від найдешевшого до найдорожчого");

            int choice = ReadInt("Оберіть пункт меню (1–5): ", 1, 5);

            isRunning = choice switch
            {
                1 => HandleExit(),
                2 => HandleAddMethod(methods),
                3 => HandleCalculateCost(methods),
                4 => HandleShowAll(methods),
                5 => HandleSortByCheapest(methods),
                _ => true
            };
        }
    }

    static bool HandleExit()
    {
        Console.WriteLine("Роботу завершено.");
        return false;
    }

    static bool HandleAddMethod(List<DeliveryMethod> methods)
    {
        try
        {
            Console.WriteLine("\nОберіть тип доставки: 1 — Стандартна, 2 — Експрес");
            int typeChoice = ReadInt("Тип (1 або 2): ", 1, 2);

            Console.Write("Введіть назву способу доставки: ");
            string? name = Console.ReadLine();

            double rate = ReadDouble("Введіть ставку за 1 кг (грн): ");

            if (typeChoice == 1)
            {
                methods.Add(new StandardDelivery(name ?? string.Empty, rate));
            }
            else
            {
                double multiplier = ReadDouble("Введіть коефіцієнт швидкості (наприклад, 1.5): ");
                double surcharge = ReadDouble("Введіть фіксовану надбавку (грн): ");
                methods.Add(new ExpressDelivery(name ?? string.Empty, rate, multiplier, surcharge));
            }

            Console.WriteLine("Спосіб доставки успішно додано до довідника.");
        }
        catch (InvalidDeliveryDataException ex)
        {
            Console.WriteLine($"Помилка даних доставки: {ex.Message}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Непередбачена помилка: {ex.Message}");
        }

        return true;
    }

    static bool HandleCalculateCost(List<DeliveryMethod> methods)
    {
        if (methods.Count == 0)
        {
            Console.WriteLine("Довідник способів доставки порожній.");
            return true;
        }

        Console.WriteLine("\n--- Оберіть спосіб доставки ---");
        for (int i = 0; i < methods.Count; i++)
        {
            Console.WriteLine($"{i + 1}. {methods[i].GetInfo()}");
        }

        try
        {
            int index = ReadInt($"Номер способу (1–{methods.Count}): ", 1, methods.Count) - 1;
            double weightKg = ReadDouble("Введіть вагу посилки в кг (0 або більше): ");

            DeliveryMethod selected = methods[index];
            double cost = selected.CalculateCost(weightKg);

            Console.WriteLine($"Вартість доставки ({selected.Name}, вага {weightKg:F2} кг): {cost:F2} грн");
        }
        catch (InvalidDeliveryDataException ex)
        {
            Console.WriteLine($"Помилка розрахунку: {ex.Message}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Непередбачена помилка: {ex.Message}");
        }

        return true;
    }

    static bool HandleShowAll(List<DeliveryMethod> methods)
    {
        Console.WriteLine("\n--- Довідник способів доставки ---");
        if (methods.Count == 0)
        {
            Console.WriteLine("Список порожній.");
            return true;
        }

        foreach (DeliveryMethod method in methods)
        {
            Console.WriteLine(method.GetInfo());
        }

        return true;
    }

    static bool HandleSortByCheapest(List<DeliveryMethod> methods)
    {
        if (methods.Count == 0)
        {
            Console.WriteLine("Немає способів доставки для сортування.");
            return true;
        }

        methods.Sort();
        Console.WriteLine("\n--- Способи доставки (від найдешевшого до найдорожчого за 1 кг) ---");
        foreach (DeliveryMethod method in methods)
        {
            Console.WriteLine(method.GetInfo());
        }

        return true;
    }

    static int ReadInt(string prompt, int min, int max)
    {
        while (true)
        {
            Console.Write(prompt);
            string? input = Console.ReadLine()?.Trim();
            if (int.TryParse(input, out int value) && value >= min && value <= max)
            {
                return value;
            }
            Console.WriteLine($"Некоректне значення. Введіть ціле число від {min} до {max}.");
        }
    }

    static double ReadDouble(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            string? input = Console.ReadLine()?.Trim().Replace(',', '.');
            if (double.TryParse(input, NumberStyles.Float, CultureInfo.InvariantCulture, out double value))
            {
                return value;
            }
            Console.WriteLine("Некоректне число. Спробуйте ще раз.");
        }
    }
}
