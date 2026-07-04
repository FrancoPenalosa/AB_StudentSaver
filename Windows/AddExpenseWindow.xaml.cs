using System;
using System.Collections.Generic;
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

namespace StudentSaver.Windows
{
    /// <summary>
    /// Interaction logic for AddExpenseWindow.xaml
    /// </summary>
    public partial class AddExpenseWindow : Window
    {
        public AddExpenseWindow()
        {
            InitializeComponent();
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(AllowanceNameBox.Text))
            {
                Msg.Text = "Enter allowance name.";
                return;
            }

            if (!decimal.TryParse(AllowanceAmountBox.Text, out decimal allowance))
            {
                Msg.Text = "Invalid allowance amount.";
                return;
            }

            if (!decimal.TryParse(BudgetLimitBox.Text, out decimal budget))
            {
                Msg.Text = "Invalid budget limit.";
                return;
            }

            AllowanceName = AllowanceNameBox.Text.Trim();
            AllowanceAmount = allowance;
            BudgetLimit = budget;

            Frequency = (FrequencyBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Weekly";

            DialogResult = true;
            Close();
        }
        public string AllowanceName { get; private set; }
        public decimal AllowanceAmount { get; private set; }
        public decimal BudgetLimit { get; private set; }
        public string Frequency { get; private set; }

        private void Clear_Click(object sender, RoutedEventArgs e)
        {
            ClearFields();
        }
        public void ClearFields()
        {
            AllowanceNameBox.Text = string.Empty;
            AllowanceAmountBox.Text = string.Empty;
            BudgetLimitBox.Text = string.Empty;
            FrequencyBox.SelectedIndex = 0;
            Msg.Text = string.Empty;
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
