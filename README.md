# AZ-305 – Document Validation Workflow

A simple hands-on Azure architecture lab for AZ-305 Module 2.

This exercise demonstrates how Azure Blob Storage, Azure Logic Apps,
Azure Functions and human approval can be combined into an automated
document-processing workflow.

## Architecture

Blob Storage
    ↓
Logic App – Blob Trigger
    ↓
Logic App – HTTP Action
    ↓
Azure Function – ValidateDocument
    ↓
Condition
    ├── VALID → Continue
    │
    └── NOT VALID
          ↓
       Condition
          ├── MANUAL_REVIEW → Approval Email
          │                       ↓
          │                  Approve / Reject
          │
          └── REJECTED → Reject

## Azure Services Used

- Azure Storage Account / Blob Storage
- Azure Logic Apps
- Azure Functions
- Office 365 Outlook approval email

## AZ-305 Concepts Demonstrated

The purpose of this lab is not simply to deploy services.

The objective is to understand why each service is selected.

### Azure Blob Storage

Used as the document landing zone.

### Azure Functions

Used for lightweight custom validation logic.

The Function checks:

- Document name
- File extension
- File size
- Whether the document requires manual review

### Azure Logic Apps

Used to orchestrate the workflow.

The Logic App:

- Detects the uploaded document
- Calls the Function
- Reads the Function response
- Routes the document
- Initiates human approval when required

### Approval Email

Used to demonstrate a human-in-the-loop workflow.

A document that requires additional review is sent to an approver.

The approver can:

- Approve
- Reject

## Example Scenario

A company receives customer documents such as:

- Passport
- Identity card
- Supporting documents

Some documents can be automatically validated.

For example:

- Is a filename present?
- Is the file type supported?
- Is the file size within the allowed limit?

However, technical validation does not necessarily mean that the
business has approved the document.

Some documents may require a compliance or manager review.

Therefore:

VALID
→ Continue automatically

MANUAL_REVIEW
→ Send approval request

REJECTED
→ Reject automatically

## Important

This is a training/demo solution.

The `review` filename rule is intentionally simplified so that students
can easily demonstrate the human approval workflow.

A production solution would normally use much more sophisticated
business and compliance rules.

## Repository Contents

- `Student-Lab.md` – Student step-by-step instructions
- `Trainer-Guide.md` – Trainer notes and talking points
- `Function/run.csx` – Azure Function code
- `Logic-App/Expressions.md` – Logic App expressions
- `Samples/test-payloads.json` – Test data

## Out of Scope

Azure Batch is intentionally not included in this workflow.

Azure Batch can be covered as a separate AZ-305 training exercise for
large-scale parallel/batch processing.

Azure VM, App Service and ACI are also not repeated here because they
were already covered in the AZ-104 practical exercises.


#Detailed Final Architecture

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
