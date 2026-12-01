using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using KavyaVerse.Core.Enums;

namespace KavyaVerse.Tests;

public class UploadIntegrationTests : IClassFixture<KavyaVerseApiFactory>
{
    private readonly KavyaVerseApiFactory _factory;

    public UploadIntegrationTests(KavyaVerseApiFactory factory)
    {
        _factory = factory;
    }

    private async Task<HttpClient> RegisterClientAsync(string username, string email)
    {
        var client = _factory.CreateClient();
        using var form = new MultipartFormDataContent
        {
            { new StringContent($"Writer {username}"), "FullName" },
            { new StringContent(username), "Username" },
            { new StringContent(email), "Email" },
            { new StringContent("Upload@1234"), "Password" },
            { new StringContent("Upload@1234"), "ConfirmPassword" }
        };
        var res = await client.PostAsync("/api/auth/register", form);
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);

        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        var token = doc.RootElement.GetProperty("data").GetProperty("accessToken").GetString()!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private static byte[] BuildMinimalPdfBytes() =>
        "%PDF-1.4\n1 0 obj\n<< /Type /Catalog >>\nendobj\ntrailer\n<< /Root 1 0 R >>\n%%EOF\n"u8.ToArray();

    private static byte[] BuildMinimalDocxBytes(string text)
    {
        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            var ct = zip.CreateEntry("[Content_Types].xml");
            using (var w = new StreamWriter(ct.Open(), Encoding.UTF8))
            {
                w.Write(@"<?xml version=""1.0"" encoding=""UTF-8""?><Types xmlns=""http://schemas.openxmlformats.org/package/2006/content-types""><Default Extension=""xml"" ContentType=""application/xml""/></Types>");
            }

            var doc = zip.CreateEntry("word/document.xml");
            using (var w = new StreamWriter(doc.Open(), Encoding.UTF8))
            {
                w.Write($@"<?xml version=""1.0"" encoding=""UTF-8""?><w:document xmlns:w=""http://schemas.openxmlformats.org/wordprocessingml/2006/main""><w:body><w:p><w:r><w:t>{text}</w:t></w:r></w:p></w:body></w:document>");
            }
        }
        return ms.ToArray();
    }

    [Fact]
    public async Task Upload_Valid_Pdf_And_Docx_And_Reject_Spoofed_Executable()
    {
        var ownerClient = await RegisterClientAsync("upload_owner", "up_owner@kavyaverse.test");
        var otherClient = await RegisterClientAsync("upload_other", "up_other@kavyaverse.test");

        var catRes = await ownerClient.GetAsync("/api/categories");
        using var catDoc = JsonDocument.Parse(await catRes.Content.ReadAsStringAsync());
        var categoryId = catDoc.RootElement.GetProperty("data")[0].GetProperty("id").GetInt32();

        // Create a PRIVATE poem and a PUBLIC poem
        var privRes = await ownerClient.PostAsJsonAsync("/api/poems", new
        {
            title = "Private PDF Manuscript",
            content = "Private content",
            contentType = (int)ContentType.Kavita,
            language = "English",
            categoryId,
            visibility = (int)PoemVisibility.Private,
            publishImmediately = true,
            allowComments = true,
            tags = Array.Empty<string>()
        });
        using var privDoc = JsonDocument.Parse(await privRes.Content.ReadAsStringAsync());
        var privatePoemId = privDoc.RootElement.GetProperty("data").GetProperty("id").GetInt32();

        // 1. Upload valid PDF attached to Private poem (Scenario #12)
        using var pdfContent = new ByteArrayContent(BuildMinimalPdfBytes());
        pdfContent.Headers.ContentType = MediaTypeHeaderValue.Parse("application/pdf");
        using var pdfForm = new MultipartFormDataContent
        {
            { pdfContent, "file", "my_poem.pdf" },
            { new StringContent(privatePoemId.ToString()), "poemId" }
        };
        var pdfUploadRes = await ownerClient.PostAsync("/api/uploads", pdfForm);
        Assert.Equal(HttpStatusCode.Created, pdfUploadRes.StatusCode);
        var pdfUploadJson = await pdfUploadRes.Content.ReadAsStringAsync();
        Assert.DoesNotContain("Storage\\Uploads", pdfUploadJson); // Physical server path never exposed!
        using var pdfJsonDoc = JsonDocument.Parse(pdfUploadJson);
        var pdfFileId = pdfJsonDoc.RootElement.GetProperty("data").GetProperty("id").GetInt32();

        // Owner can download PDF; unauthorized user CANNOT download PDF attached to Private poem!
        var ownerDownload = await ownerClient.GetAsync($"/api/uploads/{pdfFileId}/download");
        Assert.Equal(HttpStatusCode.OK, ownerDownload.StatusCode);

        var otherDownload = await otherClient.GetAsync($"/api/uploads/{pdfFileId}/download");
        Assert.Equal(HttpStatusCode.Forbidden, otherDownload.StatusCode);

        // 2. Upload valid DOCX and verify safe text preview
        using var docxContent = new ByteArrayContent(BuildMinimalDocxBytes("Hello KavyaVerse DOCX!"));
        docxContent.Headers.ContentType = MediaTypeHeaderValue.Parse("application/vnd.openxmlformats-officedocument.wordprocessingml.document");
        using var docxForm = new MultipartFormDataContent
        {
            { docxContent, "file", "story.docx" }
        };
        var docxUploadRes = await ownerClient.PostAsync("/api/uploads", docxForm);
        Assert.Equal(HttpStatusCode.Created, docxUploadRes.StatusCode);
        using var docxJsonDoc = JsonDocument.Parse(await docxUploadRes.Content.ReadAsStringAsync());
        var docxFileId = docxJsonDoc.RootElement.GetProperty("data").GetProperty("id").GetInt32();

        var previewRes = await ownerClient.GetAsync($"/api/uploads/{docxFileId}/preview");
        Assert.Equal(HttpStatusCode.OK, previewRes.StatusCode);
        Assert.Contains("Hello KavyaVerse DOCX!", await previewRes.Content.ReadAsStringAsync());

        // 3. Reject executable (.exe) and spoofed PE binary renamed to .pdf or .txt
        using var exeContent = new ByteArrayContent([0x4D, 0x5A, 0x90, 0x00]); // MZ header
        exeContent.Headers.ContentType = MediaTypeHeaderValue.Parse("application/pdf");
        using var spoofForm = new MultipartFormDataContent
        {
            { exeContent, "file", "malware.pdf" }
        };
        var spoofRes = await ownerClient.PostAsync("/api/uploads", spoofForm);
        Assert.Equal(HttpStatusCode.BadRequest, spoofRes.StatusCode);

        using var realExeForm = new MultipartFormDataContent
        {
            { new ByteArrayContent([0x4D, 0x5A]) { Headers = { ContentType = MediaTypeHeaderValue.Parse("application/octet-stream") } }, "file", "payload.exe" }
        };
        var exeRes = await ownerClient.PostAsync("/api/uploads", realExeForm);
        Assert.Equal(HttpStatusCode.BadRequest, exeRes.StatusCode);

        // 4. Other user cannot delete owner's file
        var otherDelete = await otherClient.DeleteAsync($"/api/uploads/{docxFileId}");
        Assert.Equal(HttpStatusCode.Forbidden, otherDelete.StatusCode);
    }

    [Fact]
    public async Task Update_Profile_Avatar_Supports_Png_Jpg_And_Webp()
    {
        var client = await RegisterClientAsync("avatar_writer", "avatar_writer@kavyaverse.test");

        byte[] pngBytes = Convert.FromBase64String(
            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=");
        byte[] jpgBytes = [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46, 0x00, 0x01, 0xFF, 0xD9];
        byte[] webpBytes =
        [
            (byte)'R', (byte)'I', (byte)'F', (byte)'F', 0x1A, 0x00, 0x00, 0x00,
            (byte)'W', (byte)'E', (byte)'B', (byte)'P', (byte)'V', (byte)'P', (byte)'8', (byte)' '
        ];

        var cases = new (byte[] Bytes, string FileName, string Mime, string ExpectedContentType)[]
        {
            (pngBytes, "avatar.png", "image/png", "image/png"),
            (jpgBytes, "avatar.jpg", "image/jpg", "image/jpeg"),
            (webpBytes, "avatar.webp", "image/webp", "image/webp")
        };

        foreach (var (bytes, fileName, mime, expectedContentType) in cases)
        {
            using var fileContent = new ByteArrayContent(bytes);
            fileContent.Headers.ContentType = MediaTypeHeaderValue.Parse(mime);

            using var form = new MultipartFormDataContent
            {
                { new StringContent("Avatar Writer"), "fullName" },
                { new StringContent("Updated bio"), "bio" },
                { new StringContent("false"), "removeAvatar" },
                { fileContent, "profilePicture", fileName }
            };

            var updateRes = await client.PutAsync("/api/users/profile", form);
            Assert.Equal(HttpStatusCode.OK, updateRes.StatusCode);

            using var doc = JsonDocument.Parse(await updateRes.Content.ReadAsStringAsync());
            var avatarUrl = doc.RootElement.GetProperty("data").GetProperty("profilePictureUrl").GetString();
            Assert.False(string.IsNullOrWhiteSpace(avatarUrl));

            var getAvatarRes = await client.GetAsync(avatarUrl);
            Assert.Equal(HttpStatusCode.OK, getAvatarRes.StatusCode);
            Assert.Equal(expectedContentType, getAvatarRes.Content.Headers.ContentType?.MediaType);
        }
    }
}
