# AZ-305 Student Lab
# Document Validation Workflow

## Objective

Build the following workflow:

Blob Storage
→ Logic App
→ Azure Function
→ Conditions
→ Approval Email

At the end of the lab, students should understand how Azure services
can be combined to create an automated business workflow.

---

# Part 1 – Create the Storage Account

## Step 1 – Create Storage Account

In Azure Portal:

1. Search for **Storage accounts**
2. Select **Create**
3. Select your subscription
4. Create or select a resource group

Suggested resource group:

`rg-az305-document`

Suggested storage account name:

`az305document<unique-number>`

Example:

`az305document12345`

5. Select the required region
6. Use the default recommended performance/options
7. Create the Storage Account

---

# Part 2 – Create Blob Container

Open the Storage Account.

Go to:

**Data storage → Containers**

Create a container:

```text
incoming-documents
```

Use:

**Private (no anonymous access)**

This container will be the document landing zone.

---

# Part 3 – Create the Azure Function

## Step 1 – Create Function App

In Azure Portal:

1. Search for **Function App**
2. Select **Create**
3. Select your subscription
4. Select the resource group
5. Give the Function App a unique name

Example:

```text
mytestfuncapp
```

For this training environment we are using:

- OS: Windows
- Hosting: Consumption / Windows Classic
- Runtime: .NET 8
- Programming model: In-process / C# Script

> The exact options available in the Azure Portal can change over time.
> Use the configuration available in your subscription that supports
> the C# script experience used in this lab.

Create the Function App.

---

# Part 4 – Create ValidateDocument Function

Open the Function App.

Go to:

**Functions → Create**

Create an HTTP-triggered function if the portal offers the HTTP trigger
template.

Name:

```text
ValidateDocument
```

If your existing training Function already has the HTTP trigger, continue
using that Function.

---

# Part 5 – Add Function Code

Open:

**Functions → ValidateDocument → Code + Test**

Replace the existing code with the code in:

```text
Function/run.csx
```

Save the Function.

---

# Part 6 – Test the Function

Go to:

**Code + Test → Test/Run**

Select:

```text
HTTP method: POST
```

Use the Function key required by your environment.

In the **Body** section enter:

```json
{
  "customerId": "CUST-1001",
  "documentName": "passport.pdf",
  "documentSize": 524288
}
```

Select **Run**.

Expected result:

```text
HTTP 200 OK
```

The response should contain:

```json
{
  "status": "VALID"
}
```

---

# Part 7 – Test Manual Review

Run the Function again using:

```json
{
  "customerId": "CUST-1001",
  "documentName": "passport-review.pdf",
  "documentSize": 524288
}
```

Expected result:

```json
{
  "status": "MANUAL_REVIEW"
}
```

This will later cause the Logic App to request human approval.

---

# Part 8 – Test Rejected Document

Use:

```json
{
  "customerId": "CUST-1001",
  "documentName": "passport.exe",
  "documentSize": 524288
}
```

Expected result:

```json
{
  "status": "REJECTED"
}
```

Reason:

```text
Unsupported document type
```

---

# Part 9 – Test File Size

Use:

```json
{
  "customerId": "CUST-1001",
  "documentName": "passport.pdf",
  "documentSize": 11534336
}
```

Expected result:

```json
{
  "status": "REJECTED"
}
```

Reason:

```text
Document exceeds 10 MB
```

---

# Part 10 – Create Logic App

Search Azure Portal for:

**Logic Apps**

Create a Logic App.

Suggested name:

```text
az305-document-workflow
```

For this lab, a Consumption Logic App is sufficient.

Create the Logic App.

---

# Part 11 – Add Blob Trigger

Open:

**Development Tools → Logic app designer**

Create the trigger:

```text
When a blob is added or modified (properties only) (V2)
```

This is the Azure Blob Storage trigger.

Authenticate using the connection method available in your environment.

Select:

```text
Storage Account
→ incoming-documents
```

Save the workflow.

---

# Part 12 – Test Blob Trigger

Upload a test file such as:

```text
passport.pdf
```

to:

```text
incoming-documents
```

Wait for the Logic App trigger to detect the new blob.

Go to:

**Run history**

You should eventually see a run.

---

# Part 13 – Add HTTP Action

Return to:

**Logic App Designer**

Add an action after the Blob trigger.

Search for:

```text
HTTP
```

Select the HTTP action.

Configure:

### Method

```text
POST
```

### URI

Use your Function URL:

```text
https://<FUNCTION-APP-NAME>.azurewebsites.net/api/ValidateDocument
```

### Query parameter

Add:

```text
Name: code
Value: <FUNCTION-KEY>
```

The Function key authenticates the Logic App request.

Do NOT commit the Function key to GitHub.

---

# Part 14 – HTTP Header

Add:

```text
Content-Type
```

Value:

```text
application/json
```

---

# Part 15 – Test with Static JSON

Before using dynamic content, test with a fixed body.

Body:

```json
{
  "customerId": "CUST-1001",
  "documentName": "passport.pdf",
  "documentSize": 524288
}
```

Save the Logic App.

Upload a new blob.

Check:

**Logic App → Run history**

The HTTP action should return:

```text
200 OK
```

and:

```json
{
  "status": "VALID"
}
```

---

# Part 16 – Make the HTTP Body Dynamic

Once the static body works, change the HTTP body.

Use:

```json
{
  "customerId": "CUST-1001",
  "documentName": "@{triggerBody()?['Name']}",
  "documentSize": "@{triggerBody()?['Size']}"
}
```

The important values are:

```text
Name
Size
```

These come from the Blob trigger.

Save the Logic App.

Upload:

```text
passport.pdf
```

again.

Check the HTTP action output.

---

# Part 17 – Add VALID Condition

Add a **Condition** after the HTTP action.

The purpose is:

```text
Is the Function result VALID?
```

Use the following expression:

```text
@equals(body('HTTP')?['status'], 'VALID')
```

If the expression is true:

```text
VALID
```

If false:

Continue to the next condition.

---

# Part 18 – Add MANUAL_REVIEW Condition

Inside the False branch of the first condition, add another Condition.

Use:

```text
@equals(body('HTTP')?['status'], 'MANUAL_REVIEW')
```

The logic becomes:

```text
VALID?
│
├── Yes → Valid
│
└── No
     │
     └── MANUAL_REVIEW?
          │
          ├── Yes → Approval
          │
          └── No → Rejected
```

---

# Part 19 – Add Approval Email

Inside:

```text
Condition_1 → True
```

Add:

**Office 365 Outlook → Send approval email**

Configure:

### To

Use your instructor/approver email address.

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

The approval email represents the human/business decision.

---

# Part 20 – Approval Condition

After the approval email, add another Condition.

The purpose is:

```text
Did the manager approve?
```

The exact internal action name may vary.

In the lab it may appear as:

```text
Send_approval_email
```

Use:

```text
@equals(body('Send_approval_email')?['SelectedOption'], 'Approve')
```

If your action has a different internal name, check:

**Code view**

and use the actual action name.

---

# Part 21 – Approval TRUE Branch

Inside the True branch add a simple action such as:

**Compose**

Value:

```text
Document APPROVED by manager - ready for next processing stage
```

This represents what a real system could do next.

For example:

- Archive the document
- Start another workflow
- Notify another team
- Perform OCR
- Send the document for additional processing
- Submit it to a batch process

---

# Part 22 – Approval FALSE Branch

Inside the False branch add:

**Compose**

Value:

```text
Document REJECTED by manager
```

---

# Part 23 – Test the Complete Workflow

## Test 1 – Valid

Upload:

```text
passport.pdf
```

Expected:

```text
Blob Trigger
     ↓
HTTP
     ↓
VALID = TRUE
     ↓
Continue
```

No approval should be required.

---

## Test 2 – Manual Review

Upload:

```text
passport-review.pdf
```

Expected:

```text
Blob Trigger
     ↓
HTTP
     ↓
VALID = FALSE
     ↓
MANUAL_REVIEW = TRUE
     ↓
Approval Email
```

Approve the request.

Expected:

```text
Approved
```

---

## Test 3 – Manager Rejects

Upload:

```text
passport-review.pdf
```

When the approval arrives:

Select:

```text
Reject
```

Expected:

```text
Document REJECTED by manager
```

---

## Test 4 – Unsupported File

Upload:

```text
passport.exe
```

Expected:

```text
REJECTED
```

No manager approval should be required.

---

# Final Workflow

Your completed Logic App should conceptually look like:

```text
Blob Storage
     │
     ▼
Blob Trigger
     │
     ▼
HTTP → Azure Function
     │
     ▼
Is status VALID?
     │
 ┌───┴────┐
 │        │
YES       NO
 │        │
 ▼        ▼
VALID   Is MANUAL_REVIEW?
           │
       ┌───┴────┐
       │        │
      YES       NO
       │        │
       ▼        ▼
   Approval   REJECTED
       │
   ┌───┴───┐
   │       │
Approve   Reject
   │       │
   ▼       ▼
Approved  Rejected
```

---

# Cleanup

After completing the lab, delete resources that were created specifically
for the exercise.

Recommended cleanup:

1. Delete the Logic App
2. Delete the Function App
3. Delete the Storage Account
4. Remove test blobs
5. Remove unused API connections

Do not delete shared resources used by other students or labs.
