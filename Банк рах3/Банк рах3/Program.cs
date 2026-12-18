using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BankSimulation
{
    // --- ІНТЕРФЕЙСИ ---
    public interface ILogger
    {
        void LogInfo(string message);
        void LogError(string message, Exception? ex = null);
    }

    public interface IAccountRepository
    {
        List<BankAccount> Load();
        void Save(List<BankAccount> accounts);
    }

    // --- РЕАЛІЗАЦІЯ ЛОГЕРА (ПИШЕ У ФАЙЛ, А НЕ В КОНСОЛЬ) ---
    public class FileLogger : ILogger
    {
        private readonly string _logFilePath;

        public FileLogger(string logFilePath = "bank_log.txt")
        {
            _logFilePath = logFilePath;
        }

        public void LogInfo(string message) => WriteToFile("INFO", message);

        public void LogError(string message, Exception? ex = null)
        {
            string fullMessage = ex != null ? $"{message} | Exception: {ex.Message}" : message;
            WriteToFile("ERROR", fullMessage);
        }

        private void WriteToFile(string level, string message)
        {
            try
            {
                string logLine = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [{level}] {message}{Environment.NewLine}";
                File.AppendAllText(_logFilePath, logLine);
            }
            catch
            {
                // Ігноруємо помилки запису самого логу, щоб програма не впала
            }
        }
    }

    // --- РЕАЛІЗАЦІЯ РЕПОЗИТОРІЮ (РОБОТА З JSON-ФАЙЛОМ) ---
    public class JsonAccountRepository : IAccountRepository
    {
        private readonly string _filePath;
        private readonly ILogger _logger;

        // Dependency Injection через конструктор
        public JsonAccountRepository(ILogger logger, string filePath = "bank_data.json")
        {
            _logger = logger;
            _filePath = filePath;
        }

        public List<BankAccount> Load()
        {
            if (File.Exists(_filePath))
            {
                try
                {
                    string json = File.ReadAllText(_filePath);
                    var loaded = JsonSerializer.Deserialize<List<BankAccount>>(json);
                    if (loaded != null && (loaded.Count == 0 || !string.IsNullOrEmpty(loaded[0].AccountNumber)))
                    {
                        _logger.LogInfo($"Успішно завантажено {loaded.Count} рахунків з {_filePath}.");
                        return loaded;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError($"Не вдалося прочитати файл {_filePath}. Створено нову базу.", ex);
                }
            }

            var initialAccounts = new List<BankAccount>
            {
                new StandardAccount("Олексій", "UA1001", 1500.0, "1111"),
                new SavingsAccount("Марія", "UA1002", 5000.0, "2222", 7.5),
                new CreditAccount("Іван", "UA1003", 200.0, "3333", 3000.0, 3.0)
            };
            Save(initialAccounts);
            _logger.LogInfo("Створено початкові рахунки за замовчуванням.");
            return initialAccounts;
        }

        public void Save(List<BankAccount> accounts)
        {
            try
            {
                var options = new JsonSerializerOptions
                {
                    WriteIndented = true,
                    Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
                };
                string json = JsonSerializer.Serialize(accounts, options);
                File.WriteAllText(_filePath, json);
            }
            catch (Exception ex)
            {
                _logger.LogError("Помилка збереження даних у JSON.", ex);
                throw; // Передаємо помилку вище для обробки
            }
        }
    }

    // --- БАЗОВИЙ КЛАС ---
    [JsonDerivedType(typeof(StandardAccount), typeDiscriminator: "standard")]
    [JsonDerivedType(typeof(SavingsAccount), typeDiscriminator: "savings")]
    [JsonDerivedType(typeof(CreditAccount), typeDiscriminator: "credit")]
    public abstract class BankAccount
    {
        [JsonInclude] public string OwnerName { get; private set; } = string.Empty;
        [JsonInclude] public string AccountNumber { get; private set; } = string.Empty;
        [JsonInclude] public double Balance { get; protected set; }
        [JsonInclude] public string PinCode { get; private set; } = string.Empty;
        [JsonInclude] public int FailedPinAttempts { get; private set; }
        [JsonInclude] public bool IsBlocked { get; private set; }
        [JsonInclude] private List<string> _history = new List<string>();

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

        protected void AddHistoryRecord(string record) => _history.Add(record);

        // Тепер приймає inputPin як параметр — легко тестувати в юніт-тестах!
        public bool VerifyPin(string? inputPin)
        {
            if (IsBlocked) return false;

            if (inputPin == PinCode)
            {
                FailedPinAttempts = 0;
                return true;
            }

            FailedPinAttempts++;
            int attemptsLeft = 5 - FailedPinAttempts;

            if (attemptsLeft > 0)
            {
                AddHistoryRecord($"Невдала спроба введення PIN-коду (залишилось спроб: {attemptsLeft}).");
            }
            else
            {
                IsBlocked = true;
                AddHistoryRecord("Рахунок заблоковано після 3 невдалих спроб введення PIN-коду.");
            }

            return false;
        }

        public virtual void Deposit(double amount)
        {
            if (IsBlocked)
                throw new InvalidOperationException("Рахунок заблоковано.");
            if (amount <= 0)
                throw new ArgumentException("Сума поповнення повинна бути більше 0.");

            Balance += amount;
            AddHistoryRecord($"Поповнення: +{amount} грн. Поточний баланс: {Balance} грн.");
        }

        public virtual void Withdraw(double amount)
        {
            if (IsBlocked)
                throw new InvalidOperationException("Рахунок заблоковано.");
            if (amount <= 0)
                throw new ArgumentException("Сума зняття повинна бути більше 0.");
            if (amount > Balance)
                throw new InvalidOperationException("Недостатньо коштів на рахунку.");

            Balance -= amount;
            AddHistoryRecord($"Зняття: -{amount} грн. Поточний баланс: {Balance} грн.");
        }

        public abstract string GetInfoString();
    }

    public class StandardAccount : BankAccount
    {
        [JsonConstructor] public StandardAccount() { }
        public StandardAccount(string ownerName, string accountNumber, double initialBalance, string pinCode)
            : base(ownerName, accountNumber, initialBalance, pinCode) { }

        public override string GetInfoString()
        {
            string status = IsBlocked ? "🔒 [ЗАБЛОКОВАНО]" : "🟢 [Активний]";
            return $"{status} 💳 [Звичайний] №{AccountNumber} | Власник: {OwnerName} | Баланс: {Balance:F2} грн.";
        }
    }

    public class SavingsAccount : BankAccount
    {
        [JsonInclude] public double InterestRate { get; private set; }
        [JsonConstructor] public SavingsAccount() { }
        public SavingsAccount(string ownerName, string accountNumber, double balance, string pinCode, double interestRate)
            : base(ownerName, accountNumber, balance, pinCode)
        {
            InterestRate = interestRate;
        }

        public double AddInterest()
        {
            if (IsBlocked)
                throw new InvalidOperationException("Неможливо нарахувати відсотки: рахунок заблоковано!");

            double interest = Math.Round(Balance * (InterestRate / 100.0), 2);
            Balance += interest;
            AddHistoryRecord($"Нараховано відсотки ({InterestRate}%): +{interest} грн. Поточний баланс: {Balance:F2} грн.");
            return interest;
        }

        public override string GetInfoString()
        {
            string status = IsBlocked ? "🔒 [ЗАБЛОКОВАНО]" : "🟢 [Активний]";
            return $"{status} 💰 [Ощадний]   №{AccountNumber} | Власник: {OwnerName} | Баланс: {Balance:F2} грн. | Ставка: {InterestRate}%";
        }
    }

    public class CreditAccount : BankAccount
    {
        [JsonInclude] public double CreditLimit { get; private set; }
        [JsonInclude] public double CreditCommissionRate { get; private set; }
        [JsonConstructor] public CreditAccount() { }
        public CreditAccount(string ownerName, string accountNumber, double balance, string pinCode, double creditLimit, double commissionRate = 3.0)
            : base(ownerName, accountNumber, balance, pinCode)
        {
            CreditLimit = creditLimit;
            CreditCommissionRate = commissionRate;
        }

        public void IncreaseCreditLimit(double additionalCredit)
        {
            if (IsBlocked)
                throw new InvalidOperationException("Рахунок заблоковано.");
            if (additionalCredit <= 0)
                throw new ArgumentException("Сума кредиту повинна бути більше 0!");

            CreditLimit += additionalCredit;
            AddHistoryRecord($"Оформлено додатковий кредит: +{additionalCredit} грн. Новий ліміт: {CreditLimit} грн.");
        }

        public override void Withdraw(double amount)
        {
            if (IsBlocked)
                throw new InvalidOperationException("Рахунок заблоковано.");
            if (amount <= 0)
                throw new ArgumentException("Сума зняття повинна бути більше 0!");

            double creditUsed = 0;
            if (Balance < amount)
                creditUsed = Balance > 0 ? (amount - Balance) : amount;

            double commission = Math.Round(creditUsed * (CreditCommissionRate / 100.0), 2);
            double totalDeduction = amount + commission;

            if (Balance - totalDeduction < -CreditLimit)
                throw new InvalidOperationException($"Перевищено кредитний ліміт (з урахуванням комісії {CreditCommissionRate}%)!");

            Balance -= totalDeduction;
            string commText = commission > 0 ? $" (в т.ч. комісія {CreditCommissionRate}%: {commission} грн.)" : "";
            AddHistoryRecord($"Зняття коштів: -{amount} грн.{commText}. Поточний баланс: {Balance:F2} грн.");
        }

        public override string GetInfoString()
        {
            string status = IsBlocked ? "🔒 [ЗАБЛОКОВАНО]" : "🟢 [Активний]";
            return $"{status} 💳 [Кредитний] №{AccountNumber} | Власник: {OwnerName} | Баланс: {Balance:F2} грн. | Ліміт: {CreditLimit} грн. | Комісія: {CreditCommissionRate}%";
        }
    }

    // --- СЕРВІС БАНКУ (DEPENDENCY INJECTION) ---
    public class BankService
    {
        private readonly IAccountRepository _repository;
        private readonly ILogger _logger;
        public List<BankAccount> Accounts { get; private set; }

        public BankService(IAccountRepository repository, ILogger logger)
        {
            _repository = repository;
            _logger = logger;
            Accounts = _repository.Load();
        }

        public void SaveChanges() => _repository.Save(Accounts);

        public string GenerateAccountNumber()
        {
            int maxNum = 1000;
            foreach (var acc in Accounts)
            {
                if (acc.AccountNumber.StartsWith("UA") && int.TryParse(acc.AccountNumber.Substring(2), out int num))
                {
                    if (num > maxNum) maxNum = num;
                }
            }
            return $"UA{maxNum + 1}";
        }

        public void AddAccount(BankAccount account)
        {
            Accounts.Add(account);
            SaveChanges();
            _logger.LogInfo($"Створено рахунок {account.AccountNumber} для {account.OwnerName}.");
        }

        public void DeleteAccount(BankAccount account)
        {
            Accounts.Remove(account);
            SaveChanges();
            _logger.LogInfo($"Видалено рахунок {account.AccountNumber} ({account.OwnerName}).");
        }
    }

    // --- КОНСОЛЬНИЙ ІНТЕРФЕЙС ---
    class Program
    {
        static void Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            Console.InputEncoding = System.Text.Encoding.UTF8;

            // Налаштування Dependency Injection (вручну, без зайвих пакетів)
            ILogger logger = new FileLogger("bank_log.txt");
            IAccountRepository repository = new JsonAccountRepository(logger, "bank_data.json");
            BankService bankService = new BankService(repository, logger);

            logger.LogInfo("Банківська система запущена.");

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
                try
                {
                    switch (choice)
                    {
                        case "1":
                            ShowAllAccounts(bankService.Accounts);
                            break;
                        case "2":
                            CreateNewAccount(bankService);
                            break;
                        case "3":
                            HandleDeposit(bankService, logger);
                            break;
                        case "4":
                            HandleWithdraw(bankService, logger);
                            break;
                        case "5":
                            HandleCredit(bankService, logger);
                            break;
                        case "6":
                            HandleInterest(bankService, logger);
                            break;
                        case "7":
                            var histAcc = SelectAccount(bankService.Accounts);
                            if (histAcc != null)
                            {
                                Console.WriteLine($"\n📜 Історія для №{histAcc.AccountNumber}:");
                                foreach (var item in histAcc.History)
                                    Console.WriteLine($"  • {item}");
                            }
                            break;
                        case "8":
                            var delAcc = SelectAccount(bankService.Accounts);
                            if (delAcc != null)
                            {
                                Console.Write($"⚠️ Видалити рахунок №{delAcc.AccountNumber}? (так/ні): ");
                                if (Console.ReadLine()?.Trim().ToLower() is "так" or "yes" or "y")
                                {
                                    bankService.DeleteAccount(delAcc);
                                    Console.WriteLine("🗑️ Рахунок видалено.");
                                }
                            }
                            break;
                        case "9":
                            bankService.SaveChanges();
                            logger.LogInfo("Користувач завершив роботу.");
                            Console.WriteLine("Дані збережено. До побачення!");
                            return;
                        default:
                            Console.WriteLine("❌ Некоректна дія.");
                            break;
                    }
                }
                catch (Exception ex)
                {
                    // Глобальна обробка помилок: пишемо в консоль і в лог-файл
                    Console.WriteLine($"❌ Помилка: {ex.Message}");
                    logger.LogError("Виникла помилка під час виконання операції.", ex);
                }
            }
        }

        static bool CheckPinWithUI(BankAccount acc, BankService bankService, ILogger logger)
        {
            if (acc.IsBlocked)
            {
                Console.WriteLine("🔒 РАХУНОК ЗАБЛОКОВАНО!");
                return false;
            }
            Console.Write("🔑 Введіть PIN-код: ");
            string? pin = Console.ReadLine();
            bool ok = acc.VerifyPin(pin);
            bankService.SaveChanges();

            if (!ok)
            {
                logger.LogError($"Невдалий ввід PIN для рахунку {acc.AccountNumber}. Заблоковано: {acc.IsBlocked}");
                Console.WriteLine(acc.IsBlocked ? "🚨 Рахунок ЗАБЛОКОВАНО!" : $"❌ Невірний PIN! Залишилось спроб: {3 - acc.FailedPinAttempts}");
            }
            return ok;
        }

        static void HandleDeposit(BankService service, ILogger logger)
        {
            var acc = SelectAccount(service.Accounts);
            if (acc == null || !CheckPinWithUI(acc, service, logger)) return;

            Console.Write("Введіть суму поповнення: ");
            if (double.TryParse(Console.ReadLine(), out double amount))
            {
                acc.Deposit(amount);
                service.SaveChanges();
                logger.LogInfo($"Поповнення {acc.AccountNumber} на {amount} грн.");
                Console.WriteLine($"✅ Поповнено! Баланс: {acc.Balance:F2} грн.");
            }
            else Console.WriteLine("❌ Некоректна сума!");
        }

        static void HandleWithdraw(BankService service, ILogger logger)
        {
            var acc = SelectAccount(service.Accounts);
            if (acc == null || !CheckPinWithUI(acc, service, logger)) return;

            Console.Write("Введіть суму для зняття: ");
            if (double.TryParse(Console.ReadLine(), out double amount))
            {
                acc.Withdraw(amount);
                service.SaveChanges();
                logger.LogInfo($"Зняття з {acc.AccountNumber} на суму {amount} грн.");
                Console.WriteLine($"✅ Кошти знято! Баланс: {acc.Balance:F2} грн.");
            }
            else Console.WriteLine("❌ Некоректна сума!");
        }

        static void HandleCredit(BankService service, ILogger logger)
        {
            var acc = SelectAccount(service.Accounts);
            if (acc is CreditAccount creditAcc)
            {
                Console.Write("На яку суму збільшити кредит: ");
                if (double.TryParse(Console.ReadLine(), out double add))
                {
                    creditAcc.IncreaseCreditLimit(add);
                    service.SaveChanges();
                    logger.LogInfo($"Збільшено ліміт {creditAcc.AccountNumber} на {add} грн.");
                    Console.WriteLine($"✅ Новий ліміт: {creditAcc.CreditLimit} грн.");
                }
            }
            else if (acc != null) Console.WriteLine("❌ Обраний рахунок не є кредитним!");
        }

        static void HandleInterest(BankService service, ILogger logger)
        {
            var acc = SelectAccount(service.Accounts);
            if (acc is SavingsAccount savings)
            {
                double interest = savings.AddInterest();
                service.SaveChanges();
                logger.LogInfo($"Нараховано {interest} грн відсотків на {savings.AccountNumber}.");
                Console.WriteLine($"✅ Нараховано +{interest} грн. Баланс: {savings.Balance:F2} грн.");
            }
            else if (acc != null) Console.WriteLine("❌ Обраний рахунок не є ощадним!");
        }

        static void ShowAllAccounts(List<BankAccount> accounts)
        {
            if (accounts.Count == 0) { Console.WriteLine("\n📭 Немає рахунків."); return; }
            for (int i = 0; i < accounts.Count; i++)
                Console.WriteLine($"{i + 1}. {accounts[i].GetInfoString()}");
        }

        static void CreateNewAccount(BankService service)
        {
            Console.Write("Ім'я власника: ");
            string? owner = Console.ReadLine()?.Trim();
            if (string.IsNullOrEmpty(owner)) throw new ArgumentException("Ім'я не може бути порожнім.");

            Console.WriteLine("1. Звичайний | 2. Ощадний | 3. Кредитний");
            string? typeChoice = Console.ReadLine();

            Console.Write("PIN (4 цифри): ");
            string? pin = Console.ReadLine()?.Trim();
            if (string.IsNullOrEmpty(pin) || pin.Length != 4 || !pin.All(char.IsDigit))
                throw new ArgumentException("PIN-код має складатися з 4 цифр.");

            Console.Write("Початковий баланс: ");
            if (!double.TryParse(Console.ReadLine(), out double bal) || bal < 0)
                throw new ArgumentException("Некоректний баланс.");

            string accNum = service.GenerateAccountNumber();

            switch (typeChoice)
            {
                case "1":
                    service.AddAccount(new StandardAccount(owner, accNum, bal, pin));
                    break;
                case "2":
                    Console.Write("Відсоткова ставка (%): ");
                    double rate = double.Parse(Console.ReadLine() ?? "0");
                    service.AddAccount(new SavingsAccount(owner, accNum, bal, pin, rate));
                    break;
                case "3":
                    Console.Write("Кредитний ліміт: ");
                    double limit = double.Parse(Console.ReadLine() ?? "0");
                    Console.Write("Комісія (%): ");
                    double comm = double.Parse(Console.ReadLine() ?? "3");
                    service.AddAccount(new CreditAccount(owner, accNum, bal, pin, limit, comm));
                    break;
                default:
                    throw new ArgumentException("Невірний тип рахунку.");
            }
            Console.WriteLine($"✅ Рахунок №{accNum} створено!");
        }

        static BankAccount? SelectAccount(List<BankAccount> accounts)
        {
            ShowAllAccounts(accounts);
            if (accounts.Count == 0) return null;
            Console.Write($"Номер (1-{accounts.Count}): ");
            if (int.TryParse(Console.ReadLine(), out int i) && i >= 1 && i <= accounts.Count)
                return accounts[i - 1];
            return null;
        }
    }
}
