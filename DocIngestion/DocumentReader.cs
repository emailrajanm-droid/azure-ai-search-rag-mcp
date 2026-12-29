using System.Text;
using System.Text.RegularExpressions;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

// Represents one searchable section of the source document.
public record Chunk(string Title, string Content);

public static class DocumentReader
{
    // Reads the DOCX as paragraphs and preserves heading context in each chunk.
    // One chunk per error keeps the problem description and resolution together.
    // A new error starts at a Word heading or a line like "Error 1: ..."
    public static List<Chunk> ReadChunks(string path)
    {
        using var doc = WordprocessingDocument.Open(path, false);
        var body = doc.MainDocumentPart?.Document?.Body
            ?? throw new InvalidOperationException("The document is empty.");

        var chunks = new List<Chunk>();
        var text = new StringBuilder();
        var title = "Introduction";
        var lines = 0;

        // Saves the accumulated section when a new heading or error marker begins.
        void Save()
        {
            // Skip a heading that has nothing under it
            if (lines > 1) chunks.AddRange(Split(title, text.ToString().Trim()));
            text.Clear();
            lines = 0;
        }

        // Descendants includes paragraphs inside tables as well as ordinary document paragraphs.
        foreach (var p in body.Descendants<Paragraph>())
        {
            var line = p.InnerText.Trim();
            if (line.Length == 0) continue;

            var style = p.ParagraphProperties?.ParagraphStyleId?.Val?.Value ?? "";
            if (style.StartsWith("Heading") ||
                Regex.IsMatch(line, @"^Error\s*#?\d+", RegexOptions.IgnoreCase))
            {
                Save();
                title = line;
            }
            text.AppendLine(line);
            lines++;
        }
        Save();
        return chunks;
    }

    // Splits only sections larger than the target size. Overlap retains context
    // near split boundaries and repeats the section title on later parts.
    private static IEnumerable<Chunk> Split(string title, string text, int size = 2000, int overlap = 200)
    {
        for (var start = 0; start < text.Length; start += size - overlap)
        {
            var part = text.Substring(start, Math.Min(size, text.Length - start));
            yield return new Chunk(title, start == 0 ? part : $"{title}\n{part}");
            if (start + size >= text.Length) break;
        }
    }
}