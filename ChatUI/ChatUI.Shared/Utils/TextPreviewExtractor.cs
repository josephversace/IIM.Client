using System;
using System.Collections.Generic;
using System.Text;
	using System.Text.RegularExpressions;
namespace ChatUI.Shared.Utils
{

		public static class TextPreviewExtractor
		{
			private static readonly Regex ThinkBlock =
				new("<think>(.*?)</think>", RegexOptions.Singleline | RegexOptions.IgnoreCase);

			private static readonly Regex HtmlTags =
				new("<.*?>", RegexOptions.Singleline);

			private static readonly Regex MarkdownSyntax =
				new(@"(\*\*|\*|`|#{1,6}|\[|\]|\(|\)|_|~~)", RegexOptions.Multiline);

			public static string Clean(string? input, int maxLength = 240)
			{
				if (string.IsNullOrWhiteSpace(input))
					return "";

				string txt = input;

				// Remove hidden reasoning blocks entirely
				txt = ThinkBlock.Replace(txt, "");

				// Strip HTML tags
				txt = HtmlTags.Replace(txt, "");

				// Strip markdown formatting
				txt = MarkdownSyntax.Replace(txt, "");

				// Collapse whitespace
				txt = Regex.Replace(txt, @"\s+", " ").Trim();

				// Truncate
				if (txt.Length > maxLength)
					txt = txt.Substring(0, maxLength) + "...";

				return txt;
			}
		}
	}

