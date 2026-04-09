using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Controls;
using MultiBrowser.Services;
using MultiBrowser.Models.Campaigns;
using MessageBox = System.Windows.MessageBox;
using Button = System.Windows.Controls.Button;
using UserControl = System.Windows.Controls.UserControl;

namespace MultiBrowser.Views;

public partial class BrandsView : UserControl
{
    private readonly CampaignService _campaignService;
    private BrandCampaign? _selectedCampaign;

    public BrandsView()
    {
        InitializeComponent(); // Will fail until compiled, standard for WPF code-behind
        _campaignService = new CampaignService();
        LoadBrands();
    }

    private void LoadBrands()
    {
        var brands = _campaignService.GetAllCampaigns();
        BrandsList.ItemsSource = null;
        BrandsList.ItemsSource = brands;
    }

    private void RefreshBrands_Click(object sender, RoutedEventArgs e)
    {
        _campaignService.Reload();
        LoadBrands();
    }

    private void BrandsList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (BrandsList.SelectedItem is BrandCampaign campaign)
        {
            _selectedCampaign = campaign;
            ShowCampaignDetails(campaign);
            DetailsPanel.Visibility = Visibility.Visible;
        }
        else
        {
            _selectedCampaign = null;
            DetailsPanel.Visibility = Visibility.Hidden;
        }
    }

    private void ShowCampaignDetails(BrandCampaign campaign)
    {
        SelectedBrandTitle.Text = campaign.Name;
        SelectedBrandDomain.Text = string.IsNullOrEmpty(campaign.Domain) ? "" : $"({campaign.Domain})";
        
        UpdateStats();
        RefreshReviewsGrid();
    }

    private void RefreshReviewsGrid()
    {
        if (_selectedCampaign == null) return;
        
        // Force refresh
        ReviewsGrid.ItemsSource = null;
        ReviewsGrid.ItemsSource = _selectedCampaign.Reviews;
    }

    private void UpdateStats()
    {
        if (_selectedCampaign == null) return;

        var pending = _selectedCampaign.Reviews.Count(r => r.Status == "Pending");
        var used = _selectedCampaign.Reviews.Count(r => r.Status == "Used");
        
        PendingCount.Text = pending.ToString();
        UsedCount.Text = used.ToString();
    }

    private void AddBrand_Click(object sender, RoutedEventArgs e)
    {
        // Simple Input Dialog (since we don't have a dedicated form yet)
        var input = Microsoft.VisualBasic.Interaction.InputBox("Enter Brand Name (and optionally domain, e.g. Name|domain.com):", "Add Brand", "");
        if (string.IsNullOrWhiteSpace(input)) return;

        var parts = input.Split('|');
        var name = parts[0].Trim();
        var domain = parts.Length > 1 ? parts[1].Trim() : "";

        _campaignService.GetOrCreateBrand(name, domain);
        LoadBrands();
    }

    private void ToggleImport_Click(object sender, RoutedEventArgs e)
    {
        ImportPanel.Visibility = Visibility.Visible;
        JsonInputBox.Focus();
    }
    
    private void CancelImport_Click(object sender, RoutedEventArgs e)
    {
        ImportPanel.Visibility = Visibility.Collapsed;
        JsonInputBox.Clear();
    }

    private void RunImport_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedCampaign == null) return;
        
        var text = JsonInputBox.Text.Trim();
        if (string.IsNullOrEmpty(text))
        {
             MessageBox.Show("Please paste content first.");
             return;
        }

        try
        {
            List<ReviewItem>? newReviews = null;
            
            // Try parsing as JSON array first
            if (text.StartsWith("["))
            {
                try 
                {
                    newReviews = JsonSerializer.Deserialize<List<ReviewItem>>(text, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                }
                catch { }
            }

            // Fallback: Line based parsing (Title | Content | Name) - for User copy paste
            if (newReviews == null)
            {
                newReviews = new List<ReviewItem>();
                var lines = text.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (var line in lines)
                {
                    var parts = line.Split('|');
                    if (parts.Length >= 2)
                    {
                        var item = new ReviewItem
                        {
                            Title = parts[0].Trim(),
                            Content = parts[1].Trim(),
                            ReviewerName = parts.Length > 2 ? parts[2].Trim() : "Anonymous",
                            StartRating = 5,
                            Status = "Pending"
                        };
                        newReviews.Add(item);
                    }
                }
            }

            if (newReviews != null && newReviews.Count > 0)
            {
                _selectedCampaign.Reviews.AddRange(newReviews);
                _campaignService.SaveCampaign(_selectedCampaign);
                
                RefreshReviewsGrid();
                UpdateStats();
                
                MessageBox.Show($"Imported {newReviews.Count} reviews!");
                ImportPanel.Visibility = Visibility.Collapsed;
                JsonInputBox.Clear();
            }
            else
            {
                MessageBox.Show("Could not parse content. Use JSON array or format: 'Title | Content | Name'");
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error importing: {ex.Message}");
        }
    }

    private void GenerateAI_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show("AI Generation coming soon! For now, use the Import feature.");
    }

    private void DeleteReview_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedCampaign == null) return;
        
        if (sender is Button btn && btn.DataContext is ReviewItem item)
        {
             if (MessageBox.Show($"Delete review '{item.Title}'?", "Confirm", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
             {
                 _selectedCampaign.Reviews.Remove(item);
                 _campaignService.SaveCampaign(_selectedCampaign);
                 RefreshReviewsGrid();
                 UpdateStats();
             }
        }
    }
}
