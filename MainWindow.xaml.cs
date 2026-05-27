using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace SystemRestauracji
{
    public partial class MainWindow : Window
    {
        private ObservableCollection<Dish> menu = new ObservableCollection<Dish>();
        private ObservableCollection<Order> orders = new ObservableCollection<Order>();
        private List<TableViewModel> tables = new List<TableViewModel>();
        private int orderIdCounter = 1;

        public MainWindow()
        {
            InitializeComponent();
            InitializeTables();
            InitializeDefaultMenu();
            RefreshUI();
        }

        private void InitializeTables()
        {
            for (int i = 1; i <= 12; i++)
            {
                tables.Add(new TableViewModel
                {
                    Number = i,
                    IsOccupied = false,
                    Color = "#2d5a27",
                    Icon = "🟢",
                    Label = $"Stolik {i}"
                });
                cmbTable.Items.Add($"Stolik {i}");
            }
            cmbTable.SelectedIndex = 0;
            icTables.ItemsSource = tables;
        }

        private void InitializeDefaultMenu()
        {
            var defaultDishes = new List<(string Name, decimal Price, string Category)>
            {
                ("Zupa pomidorowa", 12.00m, "Zupy"),
                ("Zupa żurek", 14.50m, "Zupy"),
                ("Schabowy z ziemniakami", 35.00m, "Dania główne"),
                ("Filet z łososia", 52.00m, "Dania główne"),
                ("Pierogi ruskie", 28.00m, "Dania główne"),
                ("Sałatka grecka", 22.00m, "Przekąski"),
                ("Nachos z dipami", 18.00m, "Przekąski"),
                ("Tiramisu", 16.00m, "Desery"),
                ("Lody 3 gałki", 12.00m, "Desery"),
                ("Kawa espresso", 8.00m, "Napoje"),
                ("Sok pomarańczowy", 7.00m, "Napoje"),
            };

            foreach (var (name, price, category) in defaultDishes)
            {
                menu.Add(new Dish { Name = name, Price = price, Category = category });
            }

            lbMenu.ItemsSource = menu;
        }

        private void AddDishButton_Click(object sender, RoutedEventArgs e)
        {
            var name = txbDishName.Text.Trim();
            if (string.IsNullOrEmpty(name))
            {
                MessageBox.Show("Podaj nazwę dania!", "Błąd", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!decimal.TryParse(txbDishPrice.Text.Replace(",", "."), System.Globalization.NumberStyles.Decimal,
                System.Globalization.CultureInfo.InvariantCulture, out decimal price) || price <= 0)
            {
                MessageBox.Show("Podaj poprawną cenę!", "Błąd", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var category = (cmbDishCategory.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Content.ToString() ?? "Inne";
            menu.Add(new Dish { Name = name, Price = price, Category = category });

            txbDishName.Clear();
            txbDishPrice.Clear();
            txbStatus.Text = $"✅ Dodano: {name} ({price:F2} zł)";
        }

        private void RemoveDishButton_Click(object sender, RoutedEventArgs e)
        {
            if (lbMenu.SelectedItem is Dish dish)
            {
                menu.Remove(dish);
                txbStatus.Text = $"🗑️ Usunięto z menu: {dish.Name}";
            }
        }

        private void AddOrderItemButton_Click(object sender, RoutedEventArgs e)
        {
            if (lbMenu.SelectedItem == null)
            {
                MessageBox.Show("Wybierz danie z menu!", "Błąd", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var dish = lbMenu.SelectedItem as Dish;
            var tableText = cmbTable.SelectedItem?.ToString() ?? "Stolik 1";
            var tableNum = int.Parse(tableText.Replace("Stolik ", ""));

            var order = new Order
            {
                Id = orderIdCounter++,
                TableNumber = tableNum,
                DishName = dish.Name,
                Price = dish.Price,
                Status = "⏳ Oczekuje",
                Time = DateTime.Now.ToString("HH:mm")
            };

            orders.Add(order);
            dgOrders.ItemsSource = orders;

            // Oznacz stolik jako zajęty
            var table = tables.FirstOrDefault(t => t.Number == tableNum);
            if (table != null)
            {
                table.IsOccupied = true;
                table.Color = "#8B1A1A";
                table.Icon = "🔴";
            }
            icTables.Items.Refresh();

            UpdateStats();
            txbStatus.Text = $"✅ Dodano zamówienie: {dish.Name} dla Stolika {tableNum}";
        }

        private void CompleteOrderButton_Click(object sender, RoutedEventArgs e)
        {
            if (dgOrders.SelectedItem is Order order && order.Status == "⏳ Oczekuje")
            {
                order.Status = "✅ Gotowe";
                dgOrders.Items.Refresh();
                UpdateStats();
                txbStatus.Text = $"✅ Zamówienie #{order.Id} zrealizowane!";
            }
        }

        private void CancelOrderButton_Click(object sender, RoutedEventArgs e)
        {
            if (dgOrders.SelectedItem is Order order && order.Status == "⏳ Oczekuje")
            {
                order.Status = "❌ Anulowane";
                dgOrders.Items.Refresh();
                UpdateStats();
                txbStatus.Text = $"❌ Zamówienie #{order.Id} anulowane.";
            }
        }

        private void GenerateReceiptButton_Click(object sender, RoutedEventArgs e)
        {
            var tableText = cmbTable.SelectedItem?.ToString() ?? "Stolik 1";
            var tableNum = int.Parse(tableText.Replace("Stolik ", ""));
            var tableOrders = orders.Where(o => o.TableNumber == tableNum && o.Status == "✅ Gotowe").ToList();

            if (!tableOrders.Any())
            {
                MessageBox.Show($"Brak zrealizowanych zamówień dla {tableText}!", "Info", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            decimal total = tableOrders.Sum(o => o.Price);
            var receipt = $"============================\n" +
                          $"        RESTAURACJA         \n" +
                          $"============================\n" +
                          $"  {tableText}  |  {DateTime.Now:dd.MM.yyyy HH:mm}\n" +
                          $"----------------------------\n";

            foreach (var o in tableOrders)
                receipt += $"  {o.DishName,-20} {o.Price:F2} zł\n";

            receipt += $"============================\n" +
                       $"  SUMA:              {total:F2} zł\n" +
                       $"============================\n" +
                       $"     Dziękujemy za wizytę!  ";

            MessageBox.Show(receipt, "🧾 Paragon", MessageBoxButton.OK, MessageBoxImage.None);

            // Zwolnij stolik
            var table = tables.FirstOrDefault(t => t.Number == tableNum);
            if (table != null && !orders.Any(o => o.TableNumber == tableNum && o.Status == "⏳ Oczekuje"))
            {
                table.IsOccupied = false;
                table.Color = "#2d5a27";
                table.Icon = "🟢";
                icTables.Items.Refresh();
            }
        }

        private void UpdateStats()
        {
            int total = orders.Count;
            int waiting = orders.Count(o => o.Status == "⏳ Oczekuje");
            int done = orders.Count(o => o.Status == "✅ Gotowe");
            int cancelled = orders.Count(o => o.Status == "❌ Anulowane");
            decimal revenue = orders.Where(o => o.Status == "✅ Gotowe").Sum(o => o.Price);

            txbStats1.Text = $"Zamówienia dzisiaj: {total}";
            txbStats2.Text = $"Oczekujące: {waiting}";
            txbStats3.Text = $"Zrealizowane: {done}";
            txbStats4.Text = $"Anulowane: {cancelled}";
            txbRevenue.Text = $"Przychód: {revenue:F2} zł";
            txbTodayRevenue.Text = $"💰 Przychód: {revenue:F2} zł";
            txbOrderCount.Text = $"📋 Zamówienia: {total}";

            // Bestsellery
            var bestsellers = orders
                .GroupBy(o => o.DishName)
                .Select(g => new { Name = g.Key, Count = g.Count() })
                .OrderByDescending(x => x.Count)
                .Take(5)
                .Select(x => $"🏆 {x.Name} ({x.Count}x)")
                .ToList();
            lbBestSellers.ItemsSource = bestsellers;
        }

        private void RefreshUI()
        {
            dgOrders.ItemsSource = orders;
            UpdateStats();
        }
    }

    public class Dish
    {
        public string Name { get; set; }
        public decimal Price { get; set; }
        public string Category { get; set; }
        public string DisplayName => Name;
        public string CategoryPrice => $"{Category} | {Price:F2} zł";
    }

    public class Order
    {
        public int Id { get; set; }
        public int TableNumber { get; set; }
        public string DishName { get; set; }
        public decimal Price { get; set; }
        public string Status { get; set; }
        public string Time { get; set; }
    }

    public class TableViewModel
    {
        public int Number { get; set; }
        public bool IsOccupied { get; set; }
        public string Color { get; set; }
        public string Icon { get; set; }
        public string Label { get; set; }
    }
}
