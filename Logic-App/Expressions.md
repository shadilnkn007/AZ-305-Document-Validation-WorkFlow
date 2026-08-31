# Logic App Expressions

These are the expressions used in the document validation workflow.

---

# 1. Dynamic HTTP Body

The HTTP action sends document information to the Function.

Example:

```json
{
  "customerId": "CUST-1001",
  "documentName": "@{triggerBody()?['Name']}",
  "documentSize": "@{triggerBody()?['Size']}"
}
```

`Name` and `Size` come from the Blob trigger.

---

# 2. VALID Condition

Condition:

```text
@equals(body('HTTP')?['status'], 'VALID')
```

Meaning:

```text
If the Function returned:

status = VALID

then continue down the valid path.
```

---

# 3. MANUAL_REVIEW Condition

Condition:

```text
@equals(body('HTTP')?['status'], 'MANUAL_REVIEW')
```

Meaning:

```text
If the Function returned:

status = MANUAL_REVIEW

then send an approval request.
```

---

# 4. Approval Condition

After the approval email:

```text
@equals(body('Send_approval_email')?['SelectedOption'], 'Approve')
```

Meaning:

```text
If the approver selected Approve
→ Approved

Otherwise
→ Rejected
```

---

# Important

The exact internal action name can vary.

For example:

```text
Send_approval_email
```

may be different in another Logic App.

Always check:

**Logic App → Code view**

before using an action name in an expression.

---

# Complete Logic

```text
HTTP
 ↓
status = VALID?
 │
 ├── YES → VALID
 │
 └── NO
      ↓
   status = MANUAL_REVIEW?
      │
      ├── YES → Approval
      │              ↓
      │         Approve?
      │          ├── YES → APPROVED
      │          └── NO  → REJECTED
      │
      └── NO → REJECTED
```
