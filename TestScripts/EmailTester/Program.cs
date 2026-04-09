using System;
using System.Text.RegularExpressions;
using MailKit.Net.Imap;
using MailKit.Search;
using MailKit;
using MimeKit;

class Program
{
    static void Main(string[] args)
    {
        Console.WriteLine("Connecting to IMAP...");

        using (var client = new ImapClient())
        {
            try
            {
                client.Connect("imap.mail.me.com", 993, true);
                client.Authenticate("allanlund91@icloud.com", "kxag-iakw-djwb-ofxy");

                var inbox = client.Inbox;
                inbox.Open(FolderAccess.ReadOnly);

                Console.WriteLine($"Total messages: {inbox.Count}");

                // Search for emails from Trustpilot or with "Trustpilot" in subject
                // checking ALL messages
                int count = inbox.Count;
                int start = 0;
                
                Console.WriteLine($"Scanning all {count} emails...");

                for (int i = count - 1; i >= start; i--)
                {
                    var message = inbox.GetMessage(i);
                    // Console.WriteLine($"[{i}] {message.Subject}"); // Too verbose

                    if (message.From.ToString().Contains("trustpilot", StringComparison.OrdinalIgnoreCase) || 
                        message.Subject.Contains("Trustpilot", StringComparison.OrdinalIgnoreCase) ||
                        message.Subject.Contains("Anmeld", StringComparison.OrdinalIgnoreCase) ||
                        message.Subject.Contains("Vurder", StringComparison.OrdinalIgnoreCase))
                    {
                        Console.WriteLine($"\n[MATCH #{i}]");
                        Console.WriteLine($"From: {message.From}");
                        Console.WriteLine($"Subject: {message.Subject}");
                        
                        var body = message.TextBody ?? message.HtmlBody ?? "";
                        string brand = ExtractBrand(message.Subject, body);
                        Console.WriteLine($"-> Detected Brand: {brand}");
                        
                        // If we find a "real" invitation (not marketing), explicitly highlight it
                        if (brand != "Unknown (Could not parse)")
                        {
                             Console.WriteLine("^^^ POSSIBLE INVITATION ^^^");
                        }
                    }
                }
                
                Console.WriteLine("\nScan complete.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
            }
            finally
            {
                client.Disconnect(true);
            }
        }
    }

    static void AnalyzeEmail(MimeMessage message)
    {
        var body = message.TextBody ?? message.HtmlBody;
        if (string.IsNullOrEmpty(body)) return;

        // Clean up HTML tags if necessary, but Regex works on strings
        // Common Trustpilot patterns in Danish
        // "Tak, fordi du har handlet hos [Brand]"
        // "Anmeld [Brand] på Trustpilot" (Subject)
        
        string brand = ExtractBrand(message.Subject, body);
        
        Console.WriteLine($"\n--- RESULT ---");
        Console.WriteLine($"DETECTED BRAND: {brand}");
        Console.WriteLine($"To confirm, Subject was: {message.Subject}");
    }

    static string ExtractBrand(string subject, string body)
    {
        // Strategy 1: "Hvor mange stjerner vil du give [Brand]?" (Subject) - High Priority
        var starRegex = new Regex(@"Hvor mange stjerner vil du give (.*?)\?", RegexOptions.IgnoreCase);
        var match = starRegex.Match(subject);
        if (match.Success)
        {
             return match.Groups[1].Value.Trim();
        }

        // Strategy 2: "del din oplevelse med [Brand]" (Subject)
        var delRegex = new Regex(@"del din oplevelse med (.*?)(?:\.|!|$)", RegexOptions.IgnoreCase);
        match = delRegex.Match(subject);
        if (match.Success)
        {
             return match.Groups[1].Value.Trim().TrimEnd('.');
        }

        // Strategy 3: Subject "Anmeld [Brand] på Trustpilot"
        var subjectRegex = new Regex(@"Anmeld (.*?) på Trustpilot", RegexOptions.IgnoreCase);
        match = subjectRegex.Match(subject);
        if (match.Success)
        {
            return match.Groups[1].Value.Trim();
        }

        // Strategy 4: Body "Tak, fordi du har handlet hos [Brand]"
        var bodyRegex = new Regex(@"Tak, fordi du har handlet hos (.*?)[!,\.]", RegexOptions.IgnoreCase);
        match = bodyRegex.Match(body);
        if (match.Success)
        {
            return match.Groups[1].Value.Trim().Replace("&#39;", "'"); 
        }
        
        // Strategy 5: "Rate [Brand]"
        var rateRegex = new Regex(@"Rate (.*?) on Trustpilot", RegexOptions.IgnoreCase);
        match = rateRegex.Match(subject);
        if (match.Success)
        {
            return match.Groups[1].Value.Trim();
        }

        return "Unknown (Could not parse)";
    }
}
