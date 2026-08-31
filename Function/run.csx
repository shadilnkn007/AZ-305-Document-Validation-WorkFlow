#r "Newtonsoft.Json"

using System;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

public static async Task<HttpResponseMessage> Run(
    HttpRequestMessage req,
    TraceWriter log)
{
    log.Info("Document validation started.");

    // Read request body
    string body = await req.Content.ReadAsStringAsync();

    if (String.IsNullOrWhiteSpace(body))
    {
        return JsonResponse(
            HttpStatusCode.BadRequest,
            new
            {
                status = "REJECTED",
                reason = "Request body is empty"
            });
    }

    // Parse JSON
    JObject data;

    try
    {
        data = JsonConvert.DeserializeObject<JObject>(body);
    }
    catch
    {
        return JsonResponse(
            HttpStatusCode.BadRequest,
            new
            {
                status = "REJECTED",
                reason = "Invalid JSON"
            });
    }

    // Read values
    string customerId = (string)data["customerId"];
    string documentName = (string)data["documentName"];

    long documentSize = 0;

    if (data["documentSize"] != null)
    {
        try
        {
            documentSize = (long)data["documentSize"];
        }
        catch
        {
            return JsonResponse(
                HttpStatusCode.BadRequest,
                new
                {
                    status = "REJECTED",
                    reason = "documentSize must be a number"
                });
        }
    }

    // Validation 1: Document name
    if (String.IsNullOrWhiteSpace(documentName))
    {
        return JsonResponse(
            HttpStatusCode.OK,
            new
            {
                customerId = customerId,
                documentName = documentName,
                status = "REJECTED",
                reason = "Document name is missing"
            });
    }

    // Validation 2: File extension
    string extension =
        System.IO.Path.GetExtension(documentName)
        .ToLowerInvariant();

    bool validExtension =
        extension == ".pdf" ||
        extension == ".jpg" ||
        extension == ".jpeg" ||
        extension == ".png";

    if (!validExtension)
    {
        return JsonResponse(
            HttpStatusCode.OK,
            new
            {
                customerId = customerId,
                documentName = documentName,
                status = "REJECTED",
                reason = "Unsupported document type"
            });
    }

    // Validation 3: File size
    if (documentSize > 10 * 1024 * 1024)
    {
        return JsonResponse(
            HttpStatusCode.OK,
            new
            {
                customerId = customerId,
                documentName = documentName,
                status = "REJECTED",
                reason = "Document exceeds 10 MB"
            });
    }

    // Validation 4: Manual review
    if (documentName.IndexOf(
        "review",
        StringComparison.OrdinalIgnoreCase) >= 0)
    {
        return JsonResponse(
            HttpStatusCode.OK,
            new
            {
                customerId = customerId,
                documentName = documentName,
                status = "MANUAL_REVIEW",
                reason = "Document requires compliance review"
            });
    }

    // Document passed validation
    return JsonResponse(
        HttpStatusCode.OK,
        new
        {
            customerId = customerId,
            documentName = documentName,
            status = "VALID",
            reason = "Document passed automated validation"
        });
}


// Helper method
private static HttpResponseMessage JsonResponse(
    HttpStatusCode statusCode,
    object payload)
{
    string json = JsonConvert.SerializeObject(payload);

    return new HttpResponseMessage(statusCode)
    {
        Content = new StringContent(
            json,
            Encoding.UTF8,
            "application/json")
    };
}
