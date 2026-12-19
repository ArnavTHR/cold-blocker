using System;
using System.Text.RegularExpressions;

namespace ColdBlocker.Services
{
    public static class WebsiteValidator
    {
        public static string? NormalizeDomain(string input)
        {
            // Reject empty input
            if (string.IsNullOrWhiteSpace(input))
            {
                return null;
            }

            // Remove surrounding whitespace
            input = input.Trim();

            // Add a protocol if missing
            if (!input.Contains("://"))
            {
                input = "https://" + input;
            }

            // Parse the URL
            if (!Uri.TryCreate(
                input,
                UriKind.Absolute,
                out Uri? uri))
            {
                return null;
            }

            // Allow only HTTP and HTTPS
            if (uri.Scheme != Uri.UriSchemeHttp &&
                uri.Scheme != Uri.UriSchemeHttps)
            {
                return null;
            }

            // Reject IP addresses and embedded credentials
            if (uri.HostNameType != UriHostNameType.Dns ||
                !string.IsNullOrEmpty(uri.UserInfo))
            {
                return null;
            }

            // Extract and normalize the domain
            string domain = uri.IdnHost
                .ToLowerInvariant()
                .TrimEnd('.');

            // Remove www prefix
            if (domain.StartsWith("www."))
            {
                domain = domain[4..];
            }

            // Check maximum domain length
            if (domain.Length > 253)
            {
                return null;
            }

            // Validate domain structure
            string pattern =
                @"^(?:[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?\.)+[a-z]{2,63}$";

            if (!Regex.IsMatch(domain, pattern))
            {
                return null;
            }

            return domain;
        }
    }
}