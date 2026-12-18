using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BankSimulation
{
    // 1. АБСТРАКЦІЯ: базовий клас є абстрактним — створити об'єкт BankAccount напряму неможливо
    [JsonDerivedType(typeof(StandardAccount), typeDiscriminator: "standard")]
    [JsonDerivedType(typeof(SavingsAccount), typeDiscriminator: "savings")]
    [JsonDerivedType(typeof(CreditAccount), typeDiscriminator: "credit")]
    abstract class BankAccount
    {
        // 2. ІНКАПСУЛЯЦІЯ: private/protected set захищає стан від зміни ззовні,
        // а [JsonInclude] дозволяє серіалізатору коректно зберігати і читати ці поля
        [JsonInclude]
        public string OwnerName { get; private set; } = string.Empty;

        [JsonInclude]
        public string AccountNumber { get; private set; } = string.Empty;

        [JsonInclude]
        public double Balance { get; protected set; }

        [JsonInclude]
        public string PinCode { get; private set; } = string.Empty;

        [JsonInclude]
        public int FailedPinAttempts { get; private set; }

        [JsonInclude]
        public bool IsBlocked { get; private set; }

        [JsonInclude]
        private List<string> _history = new List<string>();

        [JsonIgnore]
        public IReadOnlyList<string> History => _history.AsReadOnly();

        protected BankAccount() { }

        protected BankAccount(string ownerName, string accountNumber, double initialBalance, string pinCode)
        {
            OwnerName = ownerName;
            AccountNumber = accountNumber;
            Balance = initialBalance;
            PinCode = pinCode;
            FailedPinAttempts = 0;
            IsBlocked = false;
            AddHistoryRecord($"Рахунок відкрито. Початковий баланс: {initialBalance} грн.");
        }

        protected void AddHistoryRecord(string record)
        {
            _history.Add(record);
        }

        public bool VerifyPin()
        {
            if (IsBlocked)
            {
                Console.WriteLine("🔒 РАХУНОК ЗАБЛОКОВАНО через 3 невдалі спроби введення PIN-коду!");
                return false;
            }

            Console.Write("🔑 Введіть PIN-код: ");
            string? inputPin = Console.ReadLine();

            if (inputPin == PinCode)
            {
                FailedPinAttempts = 0;
                return true;
            }

            FailedPinAttempts++;
            int attemptsLeft = 3 - FailedPinAttempts;

            if (attemptsLeft > 0)
            {
                Console.WriteLine($"❌ Невірний PIN-код! Залишилось спроб: {attemptsLeft}");
                AddHistoryRecord($"Невдала спроба введення PIN-коду (залишилось спроб: {attemptsLeft}).");
            }
            else
            {
                IsBlocked = true;
                Console.WriteLine("🚨 Перевищено ліміт спроб! Рахунок ЗАБЛОКОВАНО!");
                AddHistoryRecord("🚨 Рахунок заблоковано після 3 невдалих спроб введення PIN-коду.");
            }

            return false;
        }

        public virtual bool Deposit(double amount)
        {
            if (amount <= 0)
            {
                Console.WriteLine("❌ Сума поповнення повинна бути більше 0!");
                return false;
            }

            Balance += amount;
            string msg = $"Поповнення: +{amount} грн. Поточний баланс: {Balance} грн.";
            AddHistoryRecord(msg);
            Console.WriteLine($"✅ {msg}");
            return true;
        }

        // 4. ПОЛІМОРФІЗМ: віртуальний метод, який перевизначається у спадкоємцях
        public virtual bool Withdraw(double amount)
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

        // АБСТРАКТНИЙ МЕТОД: кожен клас-спадкоємець зобов'язаний мати власну реалізацію
        public abstract void PrintInfo();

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

    // 3. НАСЛІДУВАННЯ: звичайний рахунок
    class StandardAccount : BankAccount
    {
        [JsonConstructor]
        public StandardAccount() { }

        public StandardAccount(string ownerName, string accountNumber, double initialBalance, string pinCode)
            : base(ownerName, accountNumber, initialBalance, pinCode)
        {
        }

        public override void PrintInfo()
        {
            string status = IsBlocked ? "🔒 [ЗАБЛОКОВАНО]" : "🟢 [Активний]";
            Console.WriteLine($"{status} 💳 [Звичайний] №{AccountNumber} | Власник: {OwnerName} | Баланс: {Balance:F2} грн.");
        }
    }

    // НАСЛІДУВАННЯ: ощадний рахунок
    class SavingsAccount : BankAccount
    {
        [JsonInclude]
        public double InterestRate { get; private set; }

        [JsonConstructor]
        public SavingsAccount() { }

        public SavingsAccount(string ownerName, string accountNumber, double balance, string pinCode, double interestRate)
            : base(ownerName, accountNumber, balance, pinCode)
        {
            InterestRate = interestRate;
        }

        public bool AddInterest()
        {
            if (IsBlocked)
            {
                Console.WriteLine("🔒 Неможливо нарахувати відсотки: рахунок заблоковано!");
                return false;
            }

            double interest = Math.Round(Balance * (InterestRate / 100.0), 2);
            Balance += interest;
            string msg = $"Нараховано відсотки ({InterestRate}%): +{interest} грн. Поточний баланс: {Balance:F2} грн.";
            AddHistoryRecord(msg);
            Console.WriteLine($"✅ {msg}");
            return true;
        }

        public override void PrintInfo()
        {
            string status = IsBlocked ? "🔒 [ЗАБЛОКОВАНО]" : "🟢 [Активний]";
            Console.WriteLine($"{status} 💰 [Ощадний]   №{AccountNumber} | Власник: {OwnerName} | Баланс: {Balance:F2} грн. | Ставка: {InterestRate}%");
        }
    }

    // НАСЛІДУВАННЯ: кредитний рахунок
    class CreditAccount : BankAccount
    {
        [JsonInclude]
        public double CreditLimit { get; private set; }

        [JsonInclude]
        public double CreditCommissionRate { get; private set; }

        [JsonConstructor]
        public CreditAccount() { }

        public CreditAccount(string ownerName, string accountNumber, double balance, string pinCode, double creditLimit, double commissionRate = 3.0)
            : base(ownerName, accountNumber, balance, pinCode)
        {
            CreditLimit = creditLimit;
            CreditCommissionRate = commissionRate;
        }

        public void IncreaseCreditLimit(double additionalCredit)
        {
            if (additionalCredit <= 0)
            {
                Console.WriteLine("❌ Сума кредиту повинна бути більше 0!");
                return;
            }
            CreditLimit += additionalCredit;
            string msg = $"Оформлено додатковий кредит: +{additionalCredit} грн. Новий ліміт: {CreditLimit} грн.";
            AddHistoryRecord(msg);
            Console.WriteLine($"✅ {msg}");
        }

        // ПОЛІМОРФІЗМ: своя логіка зняття коштів з урахуванням кредитного ліміту та комісії
        public override bool Withdraw(double amount)
        {
            if (amount <= 0)
            {
                Console.WriteLine("❌ Сума зняття повинна бути більше 0!");
                return false;
            }

            double creditUsed = 0;
            if (Balance < amount)
            {
                creditUsed = Balance > 0 ? (amount - Balance) : amount;
            }

            double commission = Math.Round(creditUsed * (CreditCommissionRate / 100.0), 2);
            double totalDeduction = amount + commission;

            if (Balance - totalDeduction >= -CreditLimit)
            {
                Balance -= totalDeduction;
                string commText = commission > 0 ? $" (в т.ч. комісія {CreditCommissionRate}%: {commission} грн.)" : "";
                string msg = $"Зняття коштів: -{amount} грн.{commText}. Поточний баланс: {Balance:F2} грн.";
                AddHistoryRecord(msg);
                Console.WriteLine($"✅ {msg}");
                return true;
            }

            Console.WriteLine($"❌ Перевищено кредитний ліміт (з урахуванням комісії {CreditCommissionRate}%)!");
            return false;
        }

        public override void PrintInfo()
        {
            string status = IsBlocked ? "🔒 [ЗАБЛОКОВАНО]" : "🟢 [Активний]";
            Console.WriteLine($"{status} 💳 [Кредитний] №{AccountNumber} | Власник: {OwnerName} | Баланс: {Balance:F2} грн. | Ліміт: {CreditLimit} грн. | Комісія: {CreditCommissionRate}%");
        }
    }

    class Program
    {
        private const string DataFilePath = "bank_data.json";

        static void Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            Console.InputEncoding = System.Text.Encoding.UTF8;

            List<BankAccount> accounts = LoadAccounts();

            while (true)
            {
                Console.WriteLine("\n================ 🏛️ БАНКІВСЬКА СИСТЕМА ================");
                Console.WriteLine("1. Переглянути всі рахунки");
                Console.WriteLine("2. Відкрити новий рахунок");
                Console.WriteLine("3. Поповнити рахунок");
                Console.WriteLine("4. Зняти кошти");
                Console.WriteLine("5. Взяти кредит / Збільшити кредитний ліміт");
                Console.WriteLine("6. Нарахувати відсотки");
                Console.WriteLine("7. Переглянути історію транзакцій");
                Console.WriteLine("8. Видалити рахунок");
                Console.WriteLine("9. Вийти");
                Console.Write("Виберіть дію (1-9): ");

                string? choice = Console.ReadLine();
                switch (choice)
                {
                    case "1":
                        ShowAllAccounts(accounts);
                        break;

                    case "2":
                        CreateNewAccount(accounts);
                        SaveAccounts(accounts);
                        break;

                    case "3":
                        BankAccount? depAcc = SelectAccount(accounts);
                        if (depAcc != null)
                        {
                            bool pinOk = depAcc.VerifyPin();
                            SaveAccounts(accounts);

                            if (pinOk)
                            {
                                Console.Write("Введіть суму поповнення: ");
                                if (double.TryParse(Console.ReadLine(), out double amount))
                                {
                                    if (depAcc.Deposit(amount))
                                        SaveAccounts(accounts);
                                }
                                else
                                {
                                    Console.WriteLine("❌ Некоректна сума!");
                                }
                            }
                        }
                        break;

                    case "4":
                        BankAccount? withAcc = SelectAccount(accounts);
                        if (withAcc != null)
                        {
                            bool pinOk = withAcc.VerifyPin();
                            SaveAccounts(accounts);

                            if (pinOk)
                            {
                                Console.Write("Введіть суму для зняття: ");
                                if (double.TryParse(Console.ReadLine(), out double amount))
                                {
                                    if (withAcc.Withdraw(amount))
                                        SaveAccounts(accounts);
                                }
                                else
                                {
                                    Console.WriteLine("❌ Некоректна сума!");
                                }
                            }
                        }
                        break;

                    case "5":
                        ManageCredit(accounts);
                        SaveAccounts(accounts);
                        break;

                    case "6":
                        BankAccount? savAcc = SelectAccount(accounts);
                        if (savAcc is SavingsAccount savings)
                        {
                            if (savings.AddInterest())
                                SaveAccounts(accounts);
                        }
                        else if (savAcc != null)
                        {
                            Console.WriteLine("❌ Обраний рахунок не є ощадним!");
                        }
                        break;

                    case "7":
                        BankAccount? histAcc = SelectAccount(accounts);
                        if (histAcc != null)
                        {
                            histAcc.PrintHistory();
                        }
                        break;

                    case "8":
                        DeleteAccount(accounts);
                        SaveAccounts(accounts);
                        break;

                    case "9":
                        SaveAccounts(accounts);
                        Console.WriteLine("Дані збережено. Дякуємо за використання банківської системи! 🖐️");
                        return;

                    default:
                        Console.WriteLine("❌ Некоректна дія, спробуйте ще раз.");
                        break;
                }
            }
        }

        static void ShowAllAccounts(List<BankAccount> accounts)
        {
            if (accounts.Count == 0)
            {
                Console.WriteLine("\n📭 У банку поки що немає відкритих рахунків.");
                return;
            }

            Console.WriteLine("\n--- Список усіх рахунків ---");
            for (int i = 0; i < accounts.Count; i++)
            {
                Console.Write($"{i + 1}. ");
                accounts[i].PrintInfo();
            }
        }

        static void CreateNewAccount(List<BankAccount> accounts)
        {
            Console.WriteLine("\n--- Відкриття нового рахунку ---");
            Console.Write("Введіть ім'я власника: ");
            string? owner = Console.ReadLine()?.Trim();
            if (string.IsNullOrEmpty(owner))
            {
                Console.WriteLine("❌ Ім'я не може бути порожнім!");
                return;
            }

            int existingCount = accounts.Count(a => a.OwnerName.Equals(owner, StringComparison.OrdinalIgnoreCase));
            if (existingCount > 0)
            {
                Console.WriteLine($"ℹ️ У клієнта {owner} вже є рахунків: {existingCount}. Відкриваємо ще один.");
            }

            Console.WriteLine("Оберіть тип рахунку:");
            Console.WriteLine("1. Звичайний рахунок");
            Console.WriteLine("2. Ощадний рахунок");
            Console.WriteLine("3. Кредитний рахунок");
            Console.Write("Ваш вибір (1-3): ");
            string? typeChoice = Console.ReadLine();

            Console.Write("Придумайте PIN-код з 4 цифр: ");
            string? pin = Console.ReadLine()?.Trim();
            if (string.IsNullOrEmpty(pin) || pin.Length != 4 || !pin.All(char.IsDigit))
            {
                Console.WriteLine("❌ PIN-код повинен складатися рівно з 4 цифр!");
                return;
            }

            Console.Write("Введіть початковий баланс: ");
            if (!double.TryParse(Console.ReadLine(), out double initialBalance) || initialBalance < 0)
            {
                Console.WriteLine("❌ Некоректний початковий баланс!");
                return;
            }

            string accNumber = GenerateAccountNumber(accounts);

            switch (typeChoice)
            {
                case "1":
                    accounts.Add(new StandardAccount(owner, accNumber, initialBalance, pin));
                    Console.WriteLine($"✅ Звичайний рахунок №{accNumber} для {owner} успішно створено!");
                    break;

                case "2":
                    Console.Write("Введіть річну відсоткову ставку у %: ");
                    if (!double.TryParse(Console.ReadLine(), out double rate) || rate < 0)
                    {
                        Console.WriteLine("❌ Некоректна ставка!");
                        return;
                    }
                    accounts.Add(new SavingsAccount(owner, accNumber, initialBalance, pin, rate));
                    Console.WriteLine($"✅ Ощадний рахунок №{accNumber} для {owner} успішно створено!");
                    break;

                case "3":
                    Console.Write("Введіть бажаний кредитний ліміт: ");
                    if (!double.TryParse(Console.ReadLine(), out double limit) || limit < 0)
                    {
                        Console.WriteLine("❌ Некоректний кредитний ліміт!");
                        return;
                    }
                    Console.Write("Введіть комісію за використання кредитних коштів у %: ");
                    if (!double.TryParse(Console.ReadLine(), out double comm) || comm < 0)
                    {
                        Console.WriteLine("❌ Некоректна комісія!");
                        return;
                    }
                    accounts.Add(new CreditAccount(owner, accNumber, initialBalance, pin, limit, comm));
                    Console.WriteLine($"✅ Кредитний рахунок №{accNumber} для {owner} успішно створено!");
                    break;

                default:
                    Console.WriteLine("❌ Невірний тип рахунку!");
                    break;
            }
        }

        static void ManageCredit(List<BankAccount> accounts)
        {
            BankAccount? acc = SelectAccount(accounts);
            if (acc == null) return;

            if (acc.IsBlocked)
            {
                Console.WriteLine("🔒 Рахунок заблоковано! Операції з кредитом неможливі.");
                return;
            }

            if (acc is CreditAccount creditAcc)
            {
                Console.WriteLine($"Поточний кредитний ліміт: {creditAcc.CreditLimit} грн. | Комісія: {creditAcc.CreditCommissionRate}%");
                Console.Write("На яку суму бажаєте оформити/збільшити кредит: ");
                if (double.TryParse(Console.ReadLine(), out double addCredit))
                {
                    creditAcc.IncreaseCreditLimit(addCredit);
                }
                else
                {
                    Console.WriteLine("❌ Некоректна сума!");
                }
            }
            else
            {
                Console.WriteLine("❌ Кредит можна оформити лише на кредитний рахунок! Відкрийте кредитний рахунок у пункті 2.");
            }
        }

        static void DeleteAccount(List<BankAccount> accounts)
        {
            BankAccount? acc = SelectAccount(accounts);
            if (acc == null) return;

            Console.Write($"⚠️ Ви впевнені, що хочете видалити рахунок №{acc.AccountNumber} ({acc.OwnerName})? (так/ні): ");
            string? confirm = Console.ReadLine()?.Trim().ToLower();

            if (confirm == "так" || confirm == "yes" || confirm == "y")
            {
                accounts.Remove(acc);
                Console.WriteLine($"🗑️ Рахунок №{acc.AccountNumber} видалено.");
            }
            else
            {
                Console.WriteLine("Скасовано.");
            }
        }

        static string GenerateAccountNumber(List<BankAccount> accounts)
        {
            int maxNum = 1000;
            foreach (var acc in accounts)
            {
                if (acc.AccountNumber.StartsWith("UA") && int.TryParse(acc.AccountNumber.Substring(2), out int num))
                {
                    if (num > maxNum) maxNum = num;
                }
            }
            return $"UA{maxNum + 1}";
        }

        static BankAccount? SelectAccount(List<BankAccount> accounts)
        {
            if (accounts.Count == 0)
            {
                Console.WriteLine("❌ Немає доступних рахунків.");
                return null;
            }

            Console.WriteLine("\nОберіть рахунок:");
            for (int i = 0; i < accounts.Count; i++)
            {
                string lockIcon = accounts[i].IsBlocked ? "🔒 " : "";
                Console.WriteLine($"{i + 1}. {lockIcon}№{accounts[i].AccountNumber} ({accounts[i].OwnerName}) — Баланс: {accounts[i].Balance:F2} грн.");
            }
            Console.Write($"Введіть номер (1-{accounts.Count}): ");

            if (int.TryParse(Console.ReadLine(), out int index) && index >= 1 && index <= accounts.Count)
            {
                return accounts[index - 1];
            }

            Console.WriteLine("❌ Некоректний вибір!");
            return null;
        }

        static void SaveAccounts(List<BankAccount> accounts)
        {
            try
            {
                var options = new JsonSerializerOptions
                {
                    WriteIndented = true,
                    Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
                };
                string json = JsonSerializer.Serialize(accounts, options);
                File.WriteAllText(DataFilePath, json);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"⚠️ Помилка збереження даних: {ex.Message}");
            }
        }

        static List<BankAccount> LoadAccounts()
        {
            if (File.Exists(DataFilePath))
            {
                try
                {
                    string json = File.ReadAllText(DataFilePath);
                    var loaded = JsonSerializer.Deserialize<List<BankAccount>>(json);
                    // Перевіряємо, щоб завантажені дані не були пошкодженими/порожніми від старої версії
                    if (loaded != null && (loaded.Count == 0 || !string.IsNullOrEmpty(loaded[0].AccountNumber)))
                    {
                        Console.WriteLine("📂 Дані успішно завантажено з попередньої сесії.");
                        return loaded;
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"⚠️ Не вдалося прочитати файл збереження ({ex.Message}). Створено нову базу.");
                }
            }

            var initialAccounts = new List<BankAccount>
            {
                new StandardAccount("Олексій", "UA1001", 1500.0, "1111"),
                new SavingsAccount("Марія", "UA1002", 5000.0, "2222", 7.5),
                new CreditAccount("Іван", "UA1003", 200.0, "3333", 3000.0, 3.0)
            };
            SaveAccounts(initialAccounts);
            return initialAccounts;
        }
    }
}