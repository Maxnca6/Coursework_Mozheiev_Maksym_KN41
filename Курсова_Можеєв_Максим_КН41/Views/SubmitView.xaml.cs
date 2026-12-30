using System.Windows;
using System.Windows.Controls;
using ComplaintBook.ViewModels;

namespace ComplaintBook.Views;

/// <summary>Форма реєстрації звернення.</summary>
public partial class SubmitView : UserControl
{
    public SubmitView()
    {
        InitializeComponent();
    }

    /// <summary>Коли користувач залишає поле, повідомлення про виправлені помилки зникають.</summary>
    private void OnFieldLostFocus(object sender, RoutedEventArgs e)
    {
        if (DataContext is SubmitViewModel viewModel)
        {
            viewModel.RefreshErrors();
        }
    }
}
