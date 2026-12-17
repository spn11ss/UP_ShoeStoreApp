using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using WSUniversalLib;

namespace ShoeStoreApp.Windows
{
    /// <summary>
    /// Логика взаимодействия для PurchaseCalculationWindow.xaml
    /// </summary>
    public partial class PurchaseCalculationWindow : Window
    {
        public PurchaseCalculationWindow()
        {
            InitializeComponent();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                var products = Core.Context.Products.ToList();
                ProductComboBox.ItemsSource = products;

                if (products.Count > 0)
                {
                    ProductComboBox.SelectedIndex = 0;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при загрузке списка товаров: " + ex.Message, "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ProductComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            Products selectedProduct = ProductComboBox.SelectedItem as Products;

            if (selectedProduct == null)
            {
                return;
            }

            string typeName = selectedProduct.ProductTypes?.ProductTypeName ?? "Товар";
            DescriptionTextBlock.Text = $"{typeName} — {selectedProduct.Description}";
            CategoryTextBlock.Text = $"Категория: {selectedProduct.Categories?.CategoryName ?? "—"} (ID: {selectedProduct.CategoryId})";
            SupplierTextBlock.Text = $"Поставщик: {selectedProduct.Suppliers?.SupplierName ?? "—"} (ID: {selectedProduct.SupplierId})";
            PriceTextBlock.Text = $"Базовая цена: {selectedProduct.Price:N2} руб.";
            DiscountTextBlock.Text = $"Действующая скидка: {selectedProduct.Discount}%";

            ResultBorder.Visibility = Visibility.Collapsed;
        }

        private void CalculateButton_Click(object sender, RoutedEventArgs e)
        {
            Products selectedProduct = ProductComboBox.SelectedItem as Products;

            if (selectedProduct == null)
            {
                MessageBox.Show("Выберите товар из списка.", "Предупреждение",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!int.TryParse(CountTextBox.Text.Trim(), out int count))
            {
                MessageBox.Show("Введите корректное целое число в поле количества.", "Ошибка валидации",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            Calculation calculation = new Calculation();
            int result = calculation.GetQuantityForOrder(
                selectedProduct.CategoryId,
                selectedProduct.SupplierId,
                count,
                (float)selectedProduct.Price,
                (float)selectedProduct.Discount);

            if (result == -1)
            {
                ResultBorder.Visibility = Visibility.Collapsed;
                MessageBox.Show("Не удалось выполнить расчет (метод вернул -1). Проверьте корректность количества, цены, скидки, категории и поставщика.",
                    "Ошибка расчета", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            ResultTextBlock.Text = $"{result} усл. ед.";
            ResultBorder.Visibility = Visibility.Visible;
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
