using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;

namespace ShoeStoreApp.Pages
{
    /// <summary>
    /// Логика взаимодействия для OrdersPage.xaml
    /// </summary>
    public partial class OrdersPage : Page
    {
        public static bool IsEditWindowOpen { get; set; }

        public OrdersPage()
        {
            InitializeComponent();
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            ConfigureRoleAccess();
            LoadOrders();
        }

        private void ConfigureRoleAccess()
        {
            AddOrderButton.Visibility = Visibility.Collapsed;
            DeleteOrderButton.Visibility = Visibility.Collapsed;

            if (Core.CurrentUser != null && Core.CurrentUser.RoleId == 1)
            {
                AddOrderButton.Visibility = Visibility.Visible;
                DeleteOrderButton.Visibility = Visibility.Visible;
            }
        }

        public void LoadOrders()
        {
            if (OrdersListView == null)
            {
                return;
            }

            try
            {
                OrdersListView.ItemsSource = Core.Context.Orders
                    .OrderByDescending(o => o.OrderDate)
                    .ToList();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при загрузке списка заказов: " + ex.Message, "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void AddOrderButton_Click(object sender, RoutedEventArgs e)
        {
            if (IsEditWindowOpen)
            {
                MessageBox.Show("Окно добавления или редактирования заказа уже открыто.", "Предупреждение",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            Windows.OrderEditWindow editWindow = new Windows.OrderEditWindow(null, this);
            editWindow.Show();
        }

        private void OrdersListView_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (Core.CurrentUser == null || Core.CurrentUser.RoleId != 1)
            {
                return;
            }

            Orders selectedOrder = OrdersListView.SelectedItem as Orders;

            if (selectedOrder == null)
            {
                return;
            }

            if (IsEditWindowOpen)
            {
                MessageBox.Show("Окно добавления или редактирования заказа уже открыто.", "Предупреждение",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            Windows.OrderEditWindow editWindow = new Windows.OrderEditWindow(selectedOrder.ID, this);
            editWindow.Show();
        }

        /// <summary>
        /// Удаляет выбранный заказ вместе со всеми связанными позициями товаров из базы данных после подтверждения администратором.
        /// </summary>
        /// <param name="sender">Кнопка «Удалить заказ», инициировавшая событие.</param>
        /// <param name="e">Аргументы события нажатия кнопки.</param>
        private void DeleteOrderButton_Click(object sender, RoutedEventArgs e)
        {
            Orders selectedOrder = OrdersListView.SelectedItem as Orders;

            if (selectedOrder == null)
            {
                MessageBox.Show("Выберите заказ из списка для удаления.", "Предупреждение",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            MessageBoxResult result = MessageBox.Show($"Вы действительно хотите удалить заказ №{selectedOrder.ID}?", "Подтверждение удаления",
                MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
            {
                return;
            }

            try
            {
                Orders orderToDelete = Core.Context.Orders.FirstOrDefault(o => o.ID == selectedOrder.ID);

                if (orderToDelete != null)
                {
                    List<OrderItems> relatedItems = Core.Context.OrderItems
                        .Where(op => op.OrderId == orderToDelete.ID)
                        .ToList();

                    foreach (OrderItems item in relatedItems)
                    {
                        Core.Context.OrderItems.Remove(item);
                    }

                    Core.Context.Orders.Remove(orderToDelete);
                    Core.Context.SaveChanges();

                    MessageBox.Show("Заказ успешно удален.", "Информация",
                        MessageBoxButton.OK, MessageBoxImage.Information);

                    LoadOrders();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при удалении заказа: " + ex.Message, "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}