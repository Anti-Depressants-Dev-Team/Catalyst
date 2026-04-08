using System.Windows;
using System.Windows.Input;
using Microsoft.Win32;
using Catalyst.Models;

namespace Catalyst.Views;

public partial class GameEditWindow : Window
{
    private readonly Game _originalGame;
    public Game EditableGame { get; set; }

    public GameEditWindow(Game game)
    {
        _originalGame = game;
        
        // Clone properties to avoid modifying the original until saved
        EditableGame = new Game
        {
            Id = game.Id,
            Name = game.Name,
            Description = game.Description,
            CoverFilePath = game.CoverFilePath,
            TotalTimePlayed = game.TotalTimePlayed,
            LastTimePlayed = game.LastTimePlayed,
            Command = game.Command,
            ProcessName = game.ProcessName,
            Type = game.Type,
            IsFavorite = game.IsFavorite,
            IsHidden = game.IsHidden,
            Tags = game.Tags // Note: shallow copy of tags is fine for now
        };

        InitializeComponent();
    }

    private void Header_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left)
        {
            this.DragMove();
        }
    }

    private void BrowseButton_Click(object sender, RoutedEventArgs e)
    {
        var openFileDialog = new OpenFileDialog
        {
            Title = "Select Game Banner",
            Filter = "Image Files (*.jpg;*.jpeg;*.png;*.webp)|*.jpg;*.jpeg;*.png;*.webp|All Files (*.*)|*.*",
            InitialDirectory = string.IsNullOrEmpty(EditableGame.CoverFilePath) ? null : System.IO.Path.GetDirectoryName(EditableGame.CoverFilePath)
        };

        if (openFileDialog.ShowDialog() == true)
        {
            EditableGame.CoverFilePath = openFileDialog.FileName;
        }
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        // Apply changes back to the original object
        _originalGame.Name = EditableGame.Name;
        _originalGame.Description = EditableGame.Description;
        _originalGame.CoverFilePath = EditableGame.CoverFilePath;

        this.DialogResult = true;
        this.Close();
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        this.DialogResult = false;
        this.Close();
    }
}
