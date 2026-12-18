using System;
using System.Collections.Generic;

namespace BankSimulation
{
    // 1. АБСТРАКЦІЯ ТА ІНКАПСУЛЯЦІЯ: Абстрактний базовий клас
    abstract class BankAccount
    {
        // Приватні поля (сувора інкапсуляція — прямий доступ ззовні заборонено)
        private string _ownerName;
        private string _accountNumber;
        private double _balance;
        private readonly List<string> _history = new List<string>();

        // Публічні властивості з валідацією
        public string OwnerName
        {
            get => _ownerName;
            protected set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Ім'я власника не може бути порожнім.");
                _ownerName = value;
            }
        }

        public string AccountNumber
        {
            get => _accountNumber;
            protected set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Номер рахунку не може бути порожнім.");
                _accountNumber = value;
            }
        }

        public double Balance
        {
            get => _balance;
            protected set => _balance = value;
        }

        // Тільки для читання ззовні (не можна очистити чи змінити список)
        public IReadOnlyList<string> History => _history.AsReadOnly();

        protected BankAccount(string ownerName, string accountNumber, double initialBalance)
        {
            OwnerName = ownerName;
            AccountNumber = accountNumber;
            Balance = initialBalance >= 0 ? initialBalance : 0;
            AddHistoryRecord($"Рахунок відкрито. Початковий баланс: {Balance} грн.");
        }

        // Захищений метод для безпечного додавання записів в історію
        protected void AddHistoryRecord(string message)
        {
            _history.Add(message);
        }

        // Віртуальний метод поповнення (спільна логіка для всіх рахунків)
        public virtual void Deposit(double amount)
        {
            if (amount <= 0)
            {
                Console.WriteLine("❌ Сума поповнення повинна бути більше 0!");
                return;
            }

            Balance += amount;
            string msg = $"Поповнення: +{amount} грн. Поточний баланс: {Balance} грн.";
            AddHistoryRecord(msg);
            Console.WriteLine($"✅ {msg}");
        }

        // АБСТРАКТНІ МЕТОДИ (контракт, який зобов'язаний реалізувати кожен нащадок)
        public abstract bool Withdraw(double amount);
        public abstract void PrintInfo();

        // Спільний метод виведення історії
        public void PrintHistory()
        {
            Console.WriteLine($"\n📜 Історія транзакцій для рахунку №{AccountNumber} ({OwnerName}):");
            if (_history.Count == 0)
            {
                Console.WriteLine("Історія порожня.");
                return;
            }

            foreach (var item in _history)
            {
                Console.WriteLine($"  • {item}");
            }
        }
    }

    // 2. НАСЛІДУВАННЯ: Звичайний рахунок
    class StandardAccount : BankAccount
    {
        public StandardAccount(string ownerName, string accountNumber, double balance)
            : base(ownerName, accountNumber, balance)
        {
        }

        // ПОЛІМОРФІЗМ: Перевизначення зняття коштів
        public override bool Withdraw(double amount)
        {
            if (amount <= 0)
            {
                Console.WriteLine("❌ Сума зняття повинна бути більше 0!");
                return false;
            }

            if (amount <= Balance)
            {
                Balance -= amount;
                string msg = $"Зняття: -{amount} грн. Поточний баланс: {Balance} грн.";
                AddHistoryRecord(msg);
                Console.WriteLine($"✅ {msg}");
                return true;
            }

            Console.WriteLine("❌ Недостатньо коштів на рахунку!");
            return false;
        }

        public override void PrintInfo()
        {
            Console.WriteLine($"💳 [Звичайний рахунок] №{AccountNumber} | Власник: {OwnerName} | Баланс: {Balance} грн.");
        }
    }

    // 3. НАСЛІДУВАННЯ: Ощадний рахунок
    class SavingsAccount : BankAccount
    {
        private double _interestRate;

        public double InterestRate
        {
            get => _interestRate;
            private set => _interestRate = value >= 0 ? value : 0;
        }

        public SavingsAccount(string ownerName, string accountNumber, double balance, double interestRate)
            : base(ownerName, accountNumber, balance)
        {
            InterestRate = interestRate;
        }

        // Унікальний метод ощадного рахунку
        public void AddInterest()
        {
            double interest = Balance * (InterestRate / 100.0);
            Balance += interest;
            string msg = $"Нараховано відсотки ({InterestRate}%): +{interest} грн. Поточний баланс: {Balance} грн.";
            AddHistoryRecord(msg);
            Console.WriteLine($"✅ {msg}");
        }

        // ПОЛІМОРФІЗМ: Зняття з ощадного рахунку (без уходу в мінус)
        public override bool Withdraw(double amount)
        {
            if (amount <= 0)
            {
                Console.WriteLine("❌ Сума зняття повинна бути більше 0!");
                return false;
            }

            if (amount <= Balance)
            {
                Balance -= amount;
                string msg = $"Зняття з ощадного: -{amount} грн. Поточний баланс: {Balance} грн.";
                AddHistoryRecord(msg);
                Console.WriteLine($"✅ {msg}");
                return true;
            }

            Console.WriteLine("❌ Недостатньо коштів на ощадному рахунку!");
            return false;
        }

        public override void PrintInfo()
        {
            Console.WriteLine($"💰 [Ощадний рахунок]  №{AccountNumber} | Власник: {OwnerName} | Баланс: {Balance} грн. | Ставка: {InterestRate}%");
        }
    }

    // 4. НАСЛІДУВАННЯ: Кредитний рахунок
    class CreditAccount : BankAccount
    {
        private double _creditLimit;

        public double CreditLimit
        {
            get => _creditLimit;
            private set => _creditLimit = value >= 0 ? value : 0;
        }

        public CreditAccount(string ownerName, string accountNumber, double balance, double creditLimit)
            : base(ownerName, accountNumber, balance)
        {
            CreditLimit = creditLimit;
        }

        // ПОЛІМОРФІЗМ: Перевизначення зняття з урахуванням кредитного ліміту
        public override bool Withdraw(double amount)
        {
            if (amount <= 0)
            {
                Console.WriteLine("❌ Сума зняття повинна бути більше 0!");
                return false;
            }

            if (Balance - amount >= -CreditLimit)
            {
                Balance -= amount;
                string msg = $"Зняття коштів: -{amount} грн. Поточний баланс: {Balance} грн.";
                AddHistoryRecord(msg);
                Console.WriteLine($"✅ {msg}");
                return true;
            }

            Console.WriteLine($"❌ Перевищено кредитний ліміт! Максимально доступно: {Balance + CreditLimit} грн.");
            return false;
        }

        public override void PrintInfo()
        {
            Console.WriteLine($"💳 [Кредитний рахунок] №{AccountNumber} | Власник: {OwnerName} | Баланс: {Balance} грн. | Ліміт: {CreditLimit} грн.");
        }
    }

    // 5. Головний клас із текстовим меню
    class Program
    {
        static void Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;

            // Поліморфна колекція: містить об'єкти різних класів-нащадків
            List<BankAccount> accounts = new List<BankAccount>
            {
                new StandardAccount("Олексій", "UA1001", 1500.0),
                new SavingsAccount("Марія", "UA1002", 5000.0, 7.5),
                new CreditAccount("Іван", "UA1003", 200.0, 3000.0)
            };

            while (true)
            {
                Console.WriteLine("\n================ 🏛️ БАНКІВСЬКА СИСТЕМА ================");
                Console.WriteLine("1. Переглянути всі рахунки");
                Console.WriteLine("2. Поповнити рахунок");
                Console.WriteLine("3. Зняти кошти");
                Console.WriteLine("4. Нарахувати відсотки (для ощадного)");
                Console.WriteLine("5. Переглянути історію транзакцій");
                Console.WriteLine("6. Вийти");
                Console.Write("Виберіть дію (1-6): ");

                string choice = Console.ReadLine();
                switch (choice)
                {
                    case "1":
                        Console.WriteLine("\n--- Список рахунків ---");
                        for (int i = 0; i < accounts.Count; i++)
                        {
                            Console.Write($"{i + 1}. ");
                            accounts[i].PrintInfo(); // Поліморфний виклик
                        }
                        break;

                    case "2":
                        BankAccount depAcc = SelectAccount(accounts);
                        if (depAcc != null)
                        {
                            Console.Write("Введіть суму поповнення (грн): ");
                            if (double.TryParse(Console.ReadLine(), out double amount))
                                depAcc.Deposit(amount);
                            else
                                Console.WriteLine("❌ Некоректна сума!");
                        }
                        break;

                    case "3":
                        BankAccount withAcc = SelectAccount(accounts);
                        if (withAcc != null)
                        {
                            Console.Write("Введіть суму для зняття (грн): ");
                            if (double.TryParse(Console.ReadLine(), out double amount))
                                withAcc.Withdraw(amount); // Поліморфний виклик
                            else
                                Console.WriteLine("❌ Некоректна сума!");
                        }
                        break;

                    case "4":
                        BankAccount savAcc = SelectAccount(accounts);
                        if (savAcc is SavingsAccount savings)
                        {
                            savings.AddInterest();
                        }
                        else if (savAcc != null)
                        {
                            Console.WriteLine("❌ Обраний рахунок не є ощадним!");
                        }
                        break;

                    case "5":
                        BankAccount histAcc = SelectAccount(accounts);
                        if (histAcc != null)
                        {
                            histAcc.PrintHistory();
                        }
                        break;

                    case "6":
                        Console.WriteLine("Дякуємо за використання банківської системи! 🖐️");
                        return;

                    default:
                        Console.WriteLine("❌ Некоректна дія, спробуйте ще раз.");
                        break;
                }
            }
        }

        static BankAccount SelectAccount(List<BankAccount> accounts)
        {
            Console.WriteLine("\nОберіть рахунок:");
            for (int i = 0; i < accounts.Count; i++)
            {
                Console.WriteLine($"{i + 1}. №{accounts[i].AccountNumber} ({accounts[i].OwnerName})");
            }
            Console.Write($"Введіть номер (1-{accounts.Count}): ");

            if (int.TryParse(Console.ReadLine(), out int index) && index >= 1 && index <= accounts.Count)
            {
                return accounts[index - 1];
            }

            Console.WriteLine("❌ Некоректний вибір!");
            return null;
        }
    }
}
