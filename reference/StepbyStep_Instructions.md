Absolutely. Below is the **clean, end-to-end version based on the setup that actually worked during our session**, including the portal differences we encountered.

I would keep this as your **master trainer reference**, and you can later remove the trainer notes before handing it to students.

# AZ-305 Module 2 – Document Validation Workflow

## Complete Hands-On Deployment Guide

### Final architecture

```text
                ┌──────────────────────┐
                │   Azure Blob Storage │
                │                      │
                │ incoming-documents   │
                └──────────┬───────────┘
                           │
                    New blob detected
                           │
                           ▼
                ┌──────────────────────┐
                │     Logic App        │
                │                      │
                │ Blob Trigger         │
                └──────────┬───────────┘
                           │
                      HTTP POST
                           │
                           ▼
                ┌──────────────────────┐
                │   Azure Function     │
                │   ValidateDocument   │
                │                      │
                │ Validate:            │
                │ • File name          │
                │ • Extension          │
                │ • Size               │
                │ • Manual review      │
                └──────────┬───────────┘
                           │
                           ▼
                    Validation status
                           │
                ┌──────────┴───────────┐
                │                      │
              VALID                 NOT VALID
                │                      │
                ▼                      ▼
            Continue          MANUAL_REVIEW?
                                      │
                              ┌───────┴───────┐
                              │               │
                             YES              NO
                              │               │
                              ▼               ▼
                       Approval Email      REJECTED
                              │
                       ┌──────┴──────┐
                       │             │
                    Approve         Reject
                       │             │
                       ▼             ▼
                   APPROVED       REJECTED
```

---

# Part 1 – Create the Resource Group

We will put all lab resources into one resource group.

### Step 1

Open:

**Azure Portal**

Search:

**Resource groups**

Select:

**Create**

### Step 2 – Basics

Select your:

* Subscription

Create a new resource group:

```text
rg-az305-document
```

Select the Azure region closest to your students.

For example:

```text
Central India
```

if that is your selected training region.

Click:

**Review + create**

Then:

**Create**

---

# Part 2 – Create the Storage Account

The Storage Account will act as our **document landing zone**.

### Step 1

Search:

**Storage accounts**

Select:

**Create**

### Step 2 – Basics

Subscription:

```text
Your subscription
```

Resource group:

```text
rg-az305-document
```

Storage account name:

Use a globally unique name.

For example:

```text
az305document12345
```

Storage account names must be:

* lowercase
* numbers allowed
* no spaces

### Step 3 – Performance

Use:

```text
Performance: Standard
```

### Step 4 – Redundancy

For this lab, use:

```text
Locally-redundant storage (LRS)
```

This keeps the lab inexpensive and simple.

### Step 5

Click:

**Review**

Then:

**Create**

---

# Part 3 – Create the Blob Container

Open your Storage Account.

Go to:

**Data storage → Containers**

Select:

**+ Container**

Name:

```text
incoming-documents
```

Public access level:

```text
Private
```

Click:

**Create**

You now have:

```text
Storage Account
    └── incoming-documents
```

This is where students will upload documents.

---

# Part 4 – Configure Storage Authentication / Permissions

This was one of the areas where we initially had trouble.

The Logic App Blob connector needs permission to access the storage account/container.

For this lab, we successfully used **Microsoft Entra ID authentication** rather than relying on a storage access key.

## Step 1 – Open Storage Account IAM

Open your Storage Account.

Go to:

**Access control (IAM)**

Select:

**Add → Add role assignment**

---

## Step 2 – Select the role

Search for:

```text
Storage Blob Data Contributor
```

Select:

**Storage Blob Data Contributor**

Click:

**Next**

---

## Step 3 – Assign access

Depending on the connection/authentication experience presented by your Logic App, select the appropriate identity/user.

For the setup we worked through, the authenticated Azure/Entra ID account was given access.

For a simple individual student lab, the student can assign the role to their own account if that is the identity being used by the Blob connector.

### Important distinction

This permission is **not the same thing as making the container public**.

Keep the container:

```text
Private
```

and use Entra ID/RBAC for access.

---

## Step 4 – Review

Click:

**Review + assign**

Then:

**Review + assign**

again.

Allow a little time for the RBAC permission to propagate.

---

# Part 5 – Create the Function App

Now we create the custom validation component.

Search:

**Function App**

Select:

**Create**

---

# Part 6 – Function App Basics

Select your:

**Subscription**

Resource group:

```text
rg-az305-document
```

Function App name:

Use a unique name.

Example:

```text
az305validatefunc123
```

---

# Part 7 – Runtime Configuration

This is important because we specifically encountered differences with the newer Function hosting options.

For the setup we successfully used:

### Publish

```text
Code
```

### Runtime stack

```text
.NET 8
```

### Operating System

```text
Windows
```

### Hosting plan

```text
Consumption
```

In your environment this appeared as:

```text
Consumption Windows Classic
```

### Runtime / programming model

The environment we used was:

```text
.NET 8
In-process
C# Script
```

> Portal options can change. The important point for reproducing our working lab is the **Windows Classic Consumption + .NET 8 in-process/C# script experience**.

---

# Part 8 – Create the Function App

Complete the remaining settings with the defaults suitable for the lab.

Click:

**Review + create**

Then:

**Create**

Wait for deployment to finish.

---

# Part 9 – Create the HTTP Function

Open the Function App.

Go to:

**Functions**

Select:

**Create**

If the portal gives you the template selection, select:

```text
HTTP trigger
```

Function name:

```text
ValidateDocument
```

Authorization level can be:

```text
Function
```

Create the function.

---

## Important note

You previously mentioned that you did not see an HTTP trigger option after creating the Function App.

That's because **creating the Function App and creating a Function are two different steps**.

The Function App is the hosting container.

Inside it you create:

```text
ValidateDocument
```

which is the actual HTTP-triggered function.

If your existing Function already has:

```text
Code + Test
Test/Run
HTTP method: POST
```

then you already have the correct function and **do not need to recreate it**.

---

# Part 10 – Add the Function Code

Open:

**Functions → ValidateDocument → Code + Test**

Replace the existing code with:

```csharp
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
```

Click:

**Save**

---

# Part 11 – Why We Use This Function Code

We previously tried:

```csharp
req.CreateResponse(...)
```

and your environment returned:

```text
No overload for method 'CreateResponse'
takes 2 arguments
```

Therefore this version explicitly creates:

```csharp
HttpResponseMessage
```

using:

```csharp
new HttpResponseMessage(...)
```

This is the version that worked in your environment.

---

# Part 12 – Test the Function Before Building Logic Apps

This is very important.

Don't immediately connect the Function to Logic Apps.

First prove that the Function works independently.

Go to:

**Code + Test → Test/Run**

You should see something similar to:

```text
HTTP method: POST
Key: _master / function key
Query parameters
Headers
Body
```

---

# Part 13 – Function Test #1 – VALID

Set:

```text
HTTP method: POST
```

In Body:

```json
{
  "customerId": "CUST-1001",
  "documentName": "passport.pdf",
  "documentSize": 524288
}
```

Click:

**Run**

Expected:

```text
200 OK
```

Response should contain:

```json
{
  "status": "VALID"
}
```

---

# Part 14 – Function Test #2 – MANUAL_REVIEW

Use:

```json
{
  "customerId": "CUST-1001",
  "documentName": "passport-review.pdf",
  "documentSize": 524288
}
```

Expected:

```text
200 OK
```

and:

```json
{
  "status": "MANUAL_REVIEW"
}
```

Why?

Because our training Function contains:

```text
if filename contains "review"
    → MANUAL_REVIEW
```

---

# Part 15 – Function Test #3 – REJECTED

Use:

```json
{
  "customerId": "CUST-1001",
  "documentName": "passport.exe",
  "documentSize": 524288
}
```

Expected:

```json
{
  "status": "REJECTED",
  "reason": "Unsupported document type"
}
```

---

# Part 16 – Function Test #4 – File Too Large

Use:

```json
{
  "customerId": "CUST-1001",
  "documentName": "passport.pdf",
  "documentSize": 11534336
}
```

Expected:

```json
{
  "status": "REJECTED",
  "reason": "Document exceeds 10 MB"
}
```

At this point, **the Function is finished**.

---

# Part 17 – Get the Function URL and Key

We now need to allow Logic Apps to call the Function.

Go to:

**Function → ValidateDocument**

Select:

**Get Function URL**

Choose an appropriate Function key.

Copy the URL.

It will look approximately like:

```text
https://<function-app>.azurewebsites.net/api/ValidateDocument
```

The key should be treated as a secret.

Don't put it in GitHub.

---

# Part 18 – Create the Logic App

Search:

**Logic Apps**

Select:

**Create**

For this lab:

```text
Logic App Consumption
```

is sufficient.

Resource group:

```text
rg-az305-document
```

Logic App name:

```text
az305-document-workflow
```

Create it.

---

# Part 19 – Open Logic App Designer

Open the Logic App.

Go to:

**Development Tools → Logic app designer**

You may see a blue banner saying:

> You are using the previous Logic Apps experience.

That's okay.

We successfully built the lab using that experience.

---

# Part 20 – Add the Blob Trigger

Select:

**Add a trigger**

Search for:

```text
Azure Blob Storage
```

Select:

```text
When a blob is added or modified
(properties only) (V2)
```

This is the trigger we used successfully.

---

# Part 21 – Authenticate Blob Storage

The connector will ask you to authenticate.

For our working setup, select the **Microsoft Entra ID integrated authentication** option when presented.

Sign in using the Azure/Entra ID account that has permission to the Storage Account.

This was the part where you initially couldn't see your Storage Account.

The reason was the authenticated identity did not yet have the required Blob data permission.

After assigning the appropriate:

```text
Storage Blob Data Contributor
```

permission and allowing propagation, the Storage Account/container became available.

---

# Part 22 – Select Storage Account

After authentication, you should be able to select the Storage Account.

Choose:

```text
az305documentxxxxx
```

Then select:

```text
incoming-documents
```

Your trigger should now look conceptually like:

```text
When a blob is added or modified
(properties only) (V2)

Storage Account:
az305documentxxxxx

Container:
incoming-documents
```

Save.

---

# Part 23 – Add HTTP Action

Click the:

```text +
```

under the Blob trigger.

Select:

**Add an action**

Search:

```text
HTTP
```

Select:

**HTTP**

Configure:

### Method

```text
POST
```

### URI

Your Function URL:

```text
https://<function-app>.azurewebsites.net/api/ValidateDocument
```

---

# Part 24 – Add the Function Key

In the HTTP action:

Find:

**Queries**

Add:

### Name

```text
code
```

### Value

```text
<YOUR-FUNCTION-KEY>
```

So conceptually:

```text
Queries

Name:  code
Value: <FUNCTION-KEY>
```

Yes — this is exactly what we previously discussed.

**`code` is the parameter name.**

The Function key goes in the **Value**.

---

# Part 25 – Add HTTP Header

Under:

**Headers**

Add:

### Name

```text
Content-Type
```

### Value

```text
application/json
```

---

# Part 26 – First Test With Static Body

Before trying dynamic content, I recommend doing exactly what worked for us.

In **Body**, enter:

```json
{
  "customerId": "CUST-1001",
  "documentName": "passport.pdf",
  "documentSize": 524288
}
```

Save.

Don't worry if you don't see the Dynamic Content panel.

In your Logic Apps experience, we discovered that the UI did not always present the Dynamic Content option as expected.

That's why we eventually used **Code View**.

---

# Part 27 – Test Static HTTP Call

Upload a new file to:

```text
incoming-documents
```

For example:

```text
passport.pdf
```

Wait for the Logic App trigger to run.

Go to:

**Logic App → Run history**

You should see a run.

Open the run.

You should see:

```text
Blob Trigger
     ✓
HTTP
     ✓
```

The HTTP response should be:

```text
200 OK
```

and the Function should return:

```text
VALID
```

Once this works, move to dynamic content.

---

# Part 28 – Change HTTP Body to Dynamic

Now we want the actual uploaded blob's properties to be sent to the Function.

Open:

**Logic App Designer → HTTP → Code view**

Find the HTTP action's body.

Set it to:

```json
{
  "customerId": "CUST-1001",
  "documentName": "@{triggerBody()?['Name']}",
  "documentSize": "@{triggerBody()?['Size']}"
}
```

The important part is:

```text
triggerBody()?['Name']
```

and:

```text
triggerBody()?['Size']
```

These values come from the Blob trigger.

Save the Logic App.

---

# Part 29 – Test Dynamic Body

Upload:

```text
passport.pdf
```

to:

```text
incoming-documents
```

Go to:

**Run history**

Open the latest run.

Open the:

**HTTP**

action.

Check its inputs.

You should see the actual blob name and size being passed.

For example:

```json
{
  "customerId": "CUST-1001",
  "documentName": "passport.pdf",
  "documentSize": 524288
}
```

The HTTP action should succeed.

---

# Part 30 – Add First Condition

Now the Logic App needs to make a decision based on the Function result.

Under the HTTP action select:

```text
+
```

Select:

**Condition**

You may see a screen like the one you previously showed:

```text
Choose a value
=
Choose a value
```

That's fine.

Because your designer did not expose the Dynamic Content experience we initially expected, use **manual expression entry / Code View**.

Set the condition to:

```text
@equals(body('HTTP')?['status'], 'VALID')
```

This means:

```text
Is the Function response status equal to VALID?
```

---

# Part 31 – Understand the First Condition

The workflow is now:

```text
HTTP
 │
 ▼
Is status VALID?
 │
 ├── TRUE
 │     ↓
 │   Valid
 │
 └── FALSE
       ↓
   Next condition
```

We tested this successfully.

---

# Part 32 – Add Condition #2

Inside the **False** branch of the first Condition:

Select:

```text
+
```

Add:

**Condition**

Your second condition may automatically be called:

```text
Condition_1
```

That's normal.

Use:

```text
@equals(body('HTTP')?['status'], 'MANUAL_REVIEW')
```

This means:

```text
Is the Function saying that manual review is required?
```

---

# Part 33 – Final Routing Logic

At this point you have:

```text
                 HTTP
                  │
                  ▼
            status = VALID?
              /        \
            YES         NO
             │           │
             ▼           ▼
           VALID    status = MANUAL_REVIEW?
                       /           \
                     YES            NO
                      │              │
                      ▼              ▼
                  Approval        REJECTED
```

This is the main Logic Apps orchestration lesson.

---

# Part 34 – Add Approval Email

Inside:

```text
Condition_1
    └── True
```

select:

```text
+
```

Search for:

```text
Office 365 Outlook
```

Select the approval email action that we used successfully:

```text
Send approval email
```

You don't need to use the "Start and wait for an approval" action if your current connector experience provides the working **Send approval email** action with the `Approve, Reject` user options.

---

# Part 35 – Configure Approval Email

### To

Enter your training approver email.

For a demonstration you can use your own email address.

### Subject

```text
AZ-305 Document Validation - Manager Approval Required
```

### User Options

```text
Approve, Reject
```

### Importance

```text
Normal
```

### Hide HTML message

```text
No
```

or leave the default appropriate for your environment.

### Show HTML confirmation dialog

```text
No
```

If the action provides a message/body field, enter something like:

```text
A document requires manual compliance review.

Customer: CUST-1001

Please review the document and select Approve or Reject.
```

Save.

---

# Part 36 – Why Are We Sending an Approval?

This is a very important **AZ-305 discussion point**.

The Function is performing **technical/automated validation**.

For example:

```text
Is the file a PDF?
Is it less than 10 MB?
Does it have a filename?
```

But those checks don't necessarily answer:

```text
Should the business accept this document?
```

A compliance officer or manager may need to make that decision.

Therefore:

```text
Automated validation
        ↓
Exception
        ↓
Human decision
        ↓
Continue / Reject
```

This is a:

**Human-in-the-loop architecture.**

---

# Part 37 – Test Manual Review

Upload:

```text
passport-review.pdf
```

to:

```text
incoming-documents
```

The workflow should execute:

```text
Blob Trigger
     ↓
HTTP
     ↓
VALID? → FALSE
     ↓
MANUAL_REVIEW? → TRUE
     ↓
Approval Email
```

You should receive the approval email.

---

# Part 38 – Approve the Document

In the approval email select:

```text
Approve
```

The approval action should complete successfully.

Now we need to evaluate the result.

---

# Part 39 – Add Approval Result Condition

After the approval email action, add a:

**Condition**

In our workflow, the approval action's internal name appeared as:

```text
Send_approval_email
```

The expression we used is:

```text
@equals(body('Send_approval_email')?['SelectedOption'], 'Approve')
```

### Important

If your Logic App uses a different internal action name, don't blindly use:

```text
Send_approval_email
```

Open:

**Code view**

and find the actual action name.

For example:

```text
"Send_approval_email"
```

Then use that exact name.

---

# Part 40 – True Branch – Approved

Inside the **True** branch, add:

**Compose**

Enter:

```text
Document APPROVED by manager - ready for next processing stage
```

This is only a demonstration action.

In a real solution this could instead:

```text
Approval
   ↓
Archive document
   ↓
OCR
   ↓
Extract metadata
   ↓
Update database
   ↓
Notify application
```

---

# Part 41 – False Branch – Rejected

Inside the **False** branch add:

**Compose**

Enter:

```text
Document REJECTED by manager
```

Save the Logic App.

---

# Part 42 – Complete Workflow

Your Logic App should now conceptually be:

```text
┌──────────────────────────────────────────┐
│ When a blob is added or modified (V2)   │
└───────────────────┬──────────────────────┘
                    │
                    ▼
             ┌─────────────┐
             │     HTTP    │
             │  Function   │
             └──────┬──────┘
                    │
                    ▼
             ┌─────────────┐
             │ VALID ?     │
             └──────┬──────┘
                YES │ NO
                    │
             ┌──────┘
             ▼
           VALID

                    NO
                    │
                    ▼
             ┌─────────────┐
             │MANUAL_REVIEW│
             │      ?      │
             └──────┬──────┘
                YES │ NO
                    │
              ┌─────┘
              ▼
       ┌──────────────────┐
       │ Approval Email   │
       │ Approve / Reject │
       └────────┬─────────┘
                │
                ▼
          ┌────────────┐
          │  Approved? │
          └─────┬──────┘
             YES│NO
                │
          ┌─────┴─────┐
          ▼           ▼
       APPROVED     REJECTED
```

---

# Part 43 – End-to-End Testing

Now test the complete architecture.

## Test 1 – Valid document

Upload:

```text
passport.pdf
```

Expected:

```text
Blob
 ↓
Logic App
 ↓
Function
 ↓
VALID
 ↓
Valid branch
```

No approval.

---

## Test 2 – Manual review

Upload:

```text
passport-review.pdf
```

Expected:

```text
Blob
 ↓
Logic App
 ↓
Function
 ↓
MANUAL_REVIEW
 ↓
Approval Email
```

Select:

```text
Approve
```

Expected:

```text
APPROVED
```

---

## Test 3 – Manager rejection

Upload:

```text
passport-review.pdf
```

Again.

When the approval arrives:

```text
Reject
```

Expected:

```text
REJECTED
```

---

## Test 4 – Unsupported file

Upload:

```text
passport.exe
```

Expected:

```text
REJECTED
```

No approval email.

---

## Test 5 – Large document

Use a document greater than 10 MB or test the Function directly using:

```json
{
  "customerId": "CUST-1001",
  "documentName": "passport.pdf",
  "documentSize": 11534336
}
```

Expected:

```text
REJECTED
```

Reason:

```text
Document exceeds 10 MB
```

---

# Part 44 – What Students Should Learn

Don't let the lab become just a "click here, click there" exercise.

At the end, explain the responsibilities:

| Component           | Responsibility                     |
| ------------------- | ---------------------------------- |
| Blob Storage        | Store uploaded documents           |
| Blob Trigger        | Detect new/modified documents      |
| Logic Apps          | Orchestrate workflow               |
| HTTP                | Call the validation service        |
| Azure Function      | Execute custom validation code     |
| Condition           | Route based on validation result   |
| Approval Email      | Obtain human decision              |
| Compose/next action | Represent post-approval processing |

The architectural separation is the **AZ-305 lesson**.

---

# Part 45 – Why Not Put Everything in the Function?

Ask your students:

> "Why don't we simply put the entire workflow inside the Function?"

A good answer is:

The Function is excellent for **custom code**, but Logic Apps is better suited for **workflow orchestration and integration**.

We therefore separate:

```text
Function
=
Validation logic
```

from:

```text
Logic App
=
Workflow/orchestration
```

This makes the design easier to maintain and extend.

---

# Part 46 – Why Not Use a VM?

Ask:

> "Why don't we deploy this validation application on an Azure VM?"

Because this is a lightweight, event-driven workload.

A VM would introduce:

* OS management
* Patching
* Availability considerations
* Infrastructure management
* More operational overhead

A Function is more appropriate for this small event-driven piece of code.

---

# Part 47 – What Happens in a Real Production Solution?

Our training workflow deliberately simplifies the validation.

In production you might have:

```text
Blob
 ↓
Logic App
 ↓
Function
 ↓
Document Intelligence
 ↓
Business Rules
 ↓
Customer Database
 ↓
Risk/Compliance Check
 ↓
Approval
 ↓
Processing
```

The `review` filename rule is only there to make the classroom demonstration easy.

It should **not** be presented as a real compliance mechanism.

---

# Part 48 – Why Azure Batch Is Not Included

We are deliberately stopping here.

If the approved documents now need large-scale processing:

```text
10,000 documents
       ↓
OCR
       ↓
Image conversion
       ↓
Data extraction
       ↓
Parallel processing
```

then Azure Batch becomes an interesting architectural option.

That can be your **separate Azure Batch training exercise**.

This keeps this lab manageable and prevents students from trying to learn:

```text
Functions + Logic Apps + Batch + AKS
```

all in one practical.

---

# Part 49 – Troubleshooting Reference

## Problem: Function returns 500

Check:

**Function → Monitor / Logs**

If you see:

```text
No overload for method 'CreateResponse'
takes 2 arguments
```

use the Function code provided in this guide.

---

## Problem: Function says "Request body is empty"

Check:

**Test/Run → Body**

Make sure the JSON is actually in the Body section.

Use:

```json
{
  "customerId": "CUST-1001",
  "documentName": "passport.pdf",
  "documentSize": 524288
}
```

---

## Problem: Logic App cannot see Storage Account

Check:

**Storage Account → Access Control (IAM)**

Make sure the authenticated identity has the appropriate Blob data role, such as:

```text
Storage Blob Data Contributor
```

Then wait for RBAC propagation and refresh/re-authenticate the Logic App connection if necessary.

---

## Problem: Blob upload doesn't immediately create a run

The trigger used in this lab is:

```text
When a blob is added or modified
(properties only) (V2)
```

Allow some time for the trigger to detect the new blob.

Check:

**Logic App → Run history**

---

## Problem: HTTP returns BadRequest

Open the HTTP action and inspect:

**Inputs**

Check:

```text
URI
Method
Headers
Queries
Body
```

The query should contain:

```text
code = FUNCTION KEY
```

Header:

```text
Content-Type = application/json
```

---

## Problem: HTTP says request body is empty

Check the HTTP Body.

It should contain either the test JSON:

```json
{
  "customerId": "CUST-1001",
  "documentName": "passport.pdf",
  "documentSize": 524288
}
```

or the dynamic version:

```json
{
  "customerId": "CUST-1001",
  "documentName": "@{triggerBody()?['Name']}",
  "documentSize": "@{triggerBody()?['Size']}"
}
```

---

## Problem: Dynamic Content panel doesn't appear

Don't get stuck on this.

In the Logic Apps designer we used, the Dynamic Content experience wasn't always exposed as expected.

Use:

**Code view**

and configure the body with:

```text
@{triggerBody()?['Name']}
```

and:

```text
@{triggerBody()?['Size']}
```

---

## Problem: Condition doesn't work

For VALID:

```text
@equals(body('HTTP')?['status'], 'VALID')
```

For MANUAL_REVIEW:

```text
@equals(body('HTTP')?['status'], 'MANUAL_REVIEW')
```

Make sure the action name is actually:

```text
HTTP
```

If it has another internal name, use the name shown in Code View.

---

## Problem: Approval condition doesn't work

Check the approval action's internal name.

In our workflow it was:

```text
Send_approval_email
```

Expression:

```text
@equals(body('Send_approval_email')?['SelectedOption'], 'Approve')
```

Again, if the internal name is different in another student's Logic App, use the actual name.

---

# Part 50 – Cleanup

When the class is finished, for a dedicated lab environment you can simply delete:

```text
rg-az305-document
```

This removes:

```text
Storage Account
Function App
Logic App
Other lab resources
```

### Important

Only delete the resource group if it contains **lab-only resources**.

Don't delete a shared resource group.

---

# Final Student Exercise

Once everything works, give students these challenges.

### Exercise 1

Change:

```text
10 MB
```

to:

```text
5 MB
```

---

### Exercise 2

Allow:

```text
.docx
```

as another valid document type.

---

### Exercise 3

Make documents containing:

```text
confidential
```

require manual review.

---

### Exercise 4

What happens if 10,000 documents arrive simultaneously?

Have students discuss:

* Scaling
* Event-driven architecture
* Storage
* Function scaling
* Workflow throughput
* Retry
* Monitoring
* Cost


# The AZ-305 takeaway



 **We are not learning four Azure services independently. We are learning how to select and combine services based on their responsibilities.**

```text
Blob Storage
     │
     │ Store
     ▼
Logic Apps
     │
     │ Orchestrate
     ▼
Azure Function
     │
     │ Custom logic
     ▼
Condition
     │
     ├── Valid → Continue
     │
     └── Exception
            │
            ▼
        Human Approval
            │
        ┌───┴───┐
        ▼       ▼
     Approve   Reject
```
