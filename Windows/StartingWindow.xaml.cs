using System.Windows; 
using System.Windows.Input;


namespace StudentSaver.Windows;
public partial class StartingWindow:Window{ 
    public StartingWindow()
    
    {
        InitializeComponent();
    } 
    void SignUp_Click(object s,RoutedEventArgs e)
    {new RegisterWindow().Show();Close();} 
    void Login_Click(object s,RoutedEventArgs e)
    {new LoginWindow().Show();Close();}
    void Window_KeyDown(object s,KeyEventArgs e)
    { if(e.Key==Key.A && 
            Keyboard.Modifiers==(ModifierKeys.Control|ModifierKeys.Shift))
        { 
            new AdminLoginWindow().Show(); Close(); 
        }
    }
    private void Exit_Click(object sender, RoutedEventArgs e)
    {
        MessageBoxResult result = MessageBox.Show(
            "Are you sure you want to exit StudentSaver?",
            "Exit StudentSaver",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (result == MessageBoxResult.Yes)
        {
            Application.Current.Shutdown();
        }
    }
}
