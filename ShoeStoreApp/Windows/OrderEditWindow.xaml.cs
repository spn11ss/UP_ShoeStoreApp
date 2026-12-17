using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using ShoeStoreApp.Pages;

namespace ShoeStoreApp.Windows
{
    /// <summary>
    /// Логика взаимодействия для OrderEditWindow.xaml
    /// </summary>
    public partial class OrderEditWindow : Window
    {
        private readonly int? _orderId;
        private readonly OrdersPage _parentPage;
        private Orders _currentOrder;
        private readonly List<OrderItems> _orderItems = new List<OrderItems>();
        private readonly Dictionary<int, int?> _selectedSizes = new Dictionary<int, int?>();

        /// <summary>
        /// Инициализирует окно добавления или редактирования заказа и блокирует повторное открытие окна.
        /// </summary>
        /// <param name="orderId">Идентификатор редактируемого заказа или <c>null</c> для создания нового заказа.</param>
        /// <param name="parentPage">Ссылка на родительскую страницу списка заказов для обновления таблицы после сохранения.</param>
        public OrderEditWindow(int? orderId, OrdersPage parentPage)
        {
            InitializeComponent();
            _orderId = orderId;
            _parentPage = parentPage;
            OrdersPage.IsEditWindowOpen = true;
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            LoadLists();
            LoadOrderData();
        }

        private void LoadLists()
        {
            StatusComboBox.ItemsSource = Core.Context.OrderStatuses.ToList();
            PickupPointComboBox.ItemsSource = Core.Context.PickupPoints.ToList();
            ProductComboBox.ItemsSource = Core.Context.Products.ToList();
            ClientComboBox.ItemsSource = Core.Context.Users.ToList();
        }

        private void ProductComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!(ProductComboBox.SelectedValue is int productId))
            {
                SizeComboBox.ItemsSource = null;
                return;
            }

            var availableSizes = Core.Context.ProductStocks
                .Where(ps => ps.ProductId == productId && ps.QuantityInStock > 0)
                .Select(ps => ps.Sizes)
                .OrderBy(s => s.SizeValue)
                .ToList();

            SizeComboBox.ItemsSource = availableSizes;
            if (availableSizes.Count > 0)
            {
                SizeComboBox.SelectedIndex = 0;
            }
        }

        /// <summary>
        /// Подготавливает форму для создания нового заказа или загружает данные и состав существующего заказа из базы данных.
        /// </summary>
        private void LoadOrderData()
        {
            if (_orderId == null)
            {
                Title = "Добавление заказа";
                OrderDatePicker.SelectedDate = DateTime.Today;
                DeliveryDatePicker.SelectedDate = DateTime.Today.AddDays(3);
                CodeTextBox.Text = new Random().Next(100, 999).ToString();

                if (StatusComboBox.Items.Count > 0)
                {
                    StatusComboBox.SelectedIndex = 0;
                }
                return;
            }

            Title = "Редактирование заказа";

            _currentOrder = Core.Context.Orders.FirstOrDefault(o => o.ID == _orderId.Value);

            if (_currentOrder == null)
            {
                MessageBox.Show("Не удалось найти выбранный заказ в базе данных.", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                Close();
                return;
            }

            StatusComboBox.SelectedValue = _currentOrder.OrderStatusId;
            ClientComboBox.SelectedValue = _currentOrder.UserId;
            PickupPointComboBox.SelectedValue = _currentOrder.PickupPointId;
            CodeTextBox.Text = _currentOrder.PickupCode.ToString();
            OrderDatePicker.SelectedDate = _currentOrder.OrderDate;
            DeliveryDatePicker.SelectedDate = _currentOrder.DeliveryDate;

            List<OrderItems> existingItems = Core.Context.OrderItems
                .Where(op => op.OrderId == _currentOrder.ID)
                .ToList();

            foreach (OrderItems item in existingItems)
            {
                _orderItems.Add(new OrderItems
                {
                    ProductId = item.ProductId,
                    Quantity = item.Quantity,
                    Products = item.Products
                });
            }

            RefreshOrderItemsList();
        }

        private void RefreshOrderItemsList()
        {
            OrderItemsListBox.Items.Clear();

            foreach (OrderItems item in _orderItems)
            {
                string article = item.Products?.Article?.Trim() ?? string.Empty;
                string name = item.Products?.Description?.Trim() ?? "Товар";
                string sizeText = string.Empty;

                if (_selectedSizes.TryGetValue(item.ProductId, out int? sizeId) && sizeId.HasValue)
                {
                    var size = Core.Context.Sizes.FirstOrDefault(s => s.ID == sizeId.Value);
                    if (size != null)
                    {
                        sizeText = $" (р. {size.SizeValue:0.#})";
                    }
                }

                OrderItemsListBox.Items.Add($"{article}{sizeText} | {name} — {item.Quantity} шт.");
            }
        }

        /// <summary>
        /// Проверяет выбранный товар, размер и количество, после чего добавляет позицию в состав заказа или увеличивает количество существующей позиции.
        /// </summary>
        /// <param name="sender">Кнопка добавления товара в заказ, инициировавшая событие.</param>
        /// <param name="e">Аргументы события нажатия кнопки.</param>
        private void AddProductItemButton_Click(object sender, RoutedEventArgs e)
        {
            Products selectedProduct = ProductComboBox.SelectedItem as Products;

            if (selectedProduct == null)
            {
                MessageBox.Show("Выберите товар из выпадающего списка.", "Предупреждение",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!int.TryParse(CountTextBox.Text.Trim(), out int quantity) || quantity <= 0)
            {
                MessageBox.Show("Укажите корректное количество товара (целое число больше 0).", "Ошибка валидации",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (SizeComboBox.SelectedValue is int selectedSizeId)
            {
                _selectedSizes[selectedProduct.ID] = selectedSizeId;
            }

            OrderItems existing = _orderItems.FirstOrDefault(i => i.ProductId == selectedProduct.ID);

            if (existing != null)
            {
                existing.Quantity += quantity;
            }
            else
            {
                _orderItems.Add(new OrderItems
                {
                    ProductId = selectedProduct.ID,
                    Quantity = quantity,
                    Products = selectedProduct
                });
            }

            RefreshOrderItemsList();
        }

        /// <summary>
        /// Удаляет выбранную позицию товара из списка состава текущего заказа.
        /// </summary>
        /// <param name="sender">Кнопка удаления позиции из заказа, инициировавшая событие.</param>
        /// <param name="e">Аргументы события нажатия кнопки.</param>
        private void RemoveProductItemButton_Click(object sender, RoutedEventArgs e)
        {
            int index = OrderItemsListBox.SelectedIndex;

            if (index < 0 || index >= _orderItems.Count)
            {
                MessageBox.Show("Выберите позицию в списке состава заказа, чтобы убрать её.", "Предупреждение",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            int productId = _orderItems[index].ProductId;
            _orderItems.RemoveAt(index);
            _selectedSizes.Remove(productId);
            RefreshOrderItemsList();
        }

        /// <summary>
        /// Выполняет валидацию данных заказа и сохраняет изменения в базу данных.
        /// </summary>
        /// <remarks>
        /// <para>Метод проверяет заполнение всех обязательных полей, корректность числового кода получения, соответствие даты доставки и наличие хотя бы одной товарной позиции в заказе.</para>
        /// <para>При переводе заказа в статус «Завершен» выполняется проверка достаточности остатков на складе и последующее списание количества товаров в таблице <c>ProductStocks</c> (с учетом выбранного размера, если он указан).</para>
        /// </remarks>
        /// <param name="sender">Кнопка «Сохранить», инициировавшая событие.</param>
        /// <param name="e">Аргументы события нажатия кнопки.</param>
        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (StatusComboBox.SelectedValue == null ||
                ClientComboBox.SelectedValue == null ||
                PickupPointComboBox.SelectedValue == null ||
                OrderDatePicker.SelectedDate == null ||
                DeliveryDatePicker.SelectedDate == null)
            {
                MessageBox.Show("Заполните все поля.", "Ошибка валидации",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!int.TryParse(CodeTextBox.Text.Trim(), out int code) || code <= 0)
            {
                MessageBox.Show("Код получения должен быть целым положительным числом.", "Ошибка валидации",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (DeliveryDatePicker.SelectedDate.Value < OrderDatePicker.SelectedDate.Value)
            {
                MessageBox.Show("Дата доставки не может быть раньше даты оформления заказа.", "Ошибка валидации",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (_orderItems.Count == 0)
            {
                MessageBox.Show("Добавьте в заказ хотя бы один товар.", "Ошибка валидации",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            OrderStatuses selectedStatus = StatusComboBox.SelectedItem as OrderStatuses;
            string statusName = selectedStatus?.StatusName?.Trim() ?? string.Empty;
            bool isCompletingOrder = statusName.Equals("Завершен", StringComparison.OrdinalIgnoreCase) ||
                                     statusName.Equals("Завершён", StringComparison.OrdinalIgnoreCase);

            string oldStatusName = _currentOrder?.OrderStatuses?.StatusName?.Trim() ?? string.Empty;
            bool wasAlreadyCompleted = oldStatusName.Equals("Завершен", StringComparison.OrdinalIgnoreCase) ||
                                       oldStatusName.Equals("Завершён", StringComparison.OrdinalIgnoreCase);

            if (isCompletingOrder && !wasAlreadyCompleted)
            {
                foreach (OrderItems item in _orderItems)
                {
                    Products dbProduct = Core.Context.Products.FirstOrDefault(p => p.ID == item.ProductId);
                    int stockQuantity = 0;

                    if (_selectedSizes.TryGetValue(item.ProductId, out int? sizeId) && sizeId.HasValue)
                    {
                        stockQuantity = Core.Context.ProductStocks
                            .FirstOrDefault(ps => ps.ProductId == item.ProductId && ps.SizeId == sizeId.Value)
                            ?.QuantityInStock ?? 0;
                    }
                    else
                    {
                        stockQuantity = Core.Context.ProductStocks
                            .Where(ps => ps.ProductId == item.ProductId)
                            .Sum(ps => (int?)ps.QuantityInStock) ?? 0;
                    }

                    if (dbProduct == null || item.Quantity > stockQuantity)
                    {
                        string productName = dbProduct?.Article?.Trim() ?? "Товар";
                        MessageBox.Show($"Невозможно завершить заказ: товара «{productName}» на складе недостаточно (в заказе: {item.Quantity} шт., в наличии: {stockQuantity} шт.).\n\nОтредактируйте количество товаров в заказе.",
                            "Недостаточно товара на складе", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                }
            }

            try
            {
                if (_orderId == null)
                {
                    _currentOrder = new Orders();
                    Core.Context.Orders.Add(_currentOrder);
                }

                _currentOrder.OrderStatusId = (int)StatusComboBox.SelectedValue;
                _currentOrder.UserId = (int)ClientComboBox.SelectedValue;
                _currentOrder.PickupPointId = (int)PickupPointComboBox.SelectedValue;
                _currentOrder.PickupCode = code;
                _currentOrder.OrderDate = OrderDatePicker.SelectedDate.Value;
                _currentOrder.DeliveryDate = DeliveryDatePicker.SelectedDate.Value;

                Core.Context.SaveChanges();

                List<OrderItems> oldItems = Core.Context.OrderItems
                    .Where(op => op.OrderId == _currentOrder.ID)
                    .ToList();

                foreach (OrderItems oldItem in oldItems)
                {
                    Core.Context.OrderItems.Remove(oldItem);
                }

                foreach (OrderItems item in _orderItems)
                {
                    Core.Context.OrderItems.Add(new OrderItems
                    {
                        OrderId = _currentOrder.ID,
                        ProductId = item.ProductId,
                        Quantity = item.Quantity
                    });

                    if (isCompletingOrder && !wasAlreadyCompleted)
                    {
                        if (_selectedSizes.TryGetValue(item.ProductId, out int? sizeId) && sizeId.HasValue)
                        {
                            ProductStocks stock = Core.Context.ProductStocks
                                .FirstOrDefault(ps => ps.ProductId == item.ProductId && ps.SizeId == sizeId.Value);

                            if (stock != null)
                            {
                                stock.QuantityInStock -= item.Quantity;
                            }
                        }
                        else
                        {
                            int remaining = item.Quantity;
                            List<ProductStocks> stocks = Core.Context.ProductStocks
                                .Where(ps => ps.ProductId == item.ProductId && ps.QuantityInStock > 0)
                                .ToList();

                            foreach (ProductStocks stock in stocks)
                            {
                                if (remaining <= 0)
                                {
                                    break;
                                }

                                int deduct = Math.Min(stock.QuantityInStock, remaining);
                                stock.QuantityInStock -= deduct;
                                remaining -= deduct;
                            }
                        }
                    }
                }

                Core.Context.SaveChanges();

                MessageBox.Show(isCompletingOrder && !wasAlreadyCompleted ? "Заказ завершен, остатки товаров на складе обновлены." : "Данные заказа успешно сохранены.",
                    "Информация", MessageBoxButton.OK, MessageBoxImage.Information);

                _parentPage?.LoadOrders();
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при сохранении заказа: " + ex.Message, "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void Window_Closing(object sender, CancelEventArgs e)
        {
            OrdersPage.IsEditWindowOpen = false;
        }
    }
}
