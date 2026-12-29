# FinCore 365

Banking client management on Microsoft Dataverse. Portfolio project, fictional data only. In development.

## Dataverse plugins (C#)

| Plugin | What it does | Stage |
|---|---|---|
| ValidateClientRegistration | Rejects a client with no name, an invalid LEI or a duplicate LEI | PreValidation |
| ValidateOnboardingTransition | Stops applications skipping stages, and requires a reason to reject | PreOperation |
| CreateWelcomeTask | Creates a follow-up task for the owner when an account is activated | PostOperation |
| CalculateClientRisk | Sets a risk score and rating that users cannot override | PreOperation |

The risk rules are for demonstration only. This is not a certified compliance solution.

## Asset servicing (in progress)

A simulated custodian's back office: securities, client holdings, settlement instructions and dividends.

| Piece | What it does | Type |
|---|---|---|
| ValidateSecurity | Rejects a missing, invalid (ISO 6166 check digit) or duplicate ISIN, and stores it in upper case | Plugin, PreValidation |
| ValidateSettlementInstruction | Four-eyes control on settlement instructions: valid SWIFT BIC, no self-approval, approver stamped by the system, and new bank details on an approved instruction send it back for approval | Plugin, PreOperation |
| fc_CalculateEntitlements | Bound Custom API on a corporate action: one entitlement per holding (units x rate, less withholding tax), refuses to run twice or before the record date, locks the row so two clicks at once cannot both run, reads holdings page by page | Custom API + plugin |

The calculation rules live in `Domain/` with no Dataverse dependency, so they are unit tested on their own.
Each plugin's registration (message, stage, filtering columns, pre-image) is written at the top of its class.

### Tables

| Table | Key columns |
|---|---|
| fc_security | fc_name, fc_isin (alternate key) |
| fc_holding | fc_accountid (client), fc_securityid, fc_units; alternate key on client + security, so a client cannot hold the same security twice |
| fc_settlementinstruction | fc_accountid (client), fc_bic, fc_accountnumber, fc_currency, fc_status (Draft, Pending Approval, Approved, Rejected), fc_approvedby, fc_approvedon |
| fc_corporateaction | fc_securityid, fc_recorddate, fc_rateperunit, fc_withholdingtaxpercent, fc_status (Announced, Entitlements Calculated), fc_calculationrequestedon (used for the row lock) |
| fc_entitlement | fc_corporateactionid, fc_holdingid, fc_accountid, fc_units, fc_grossamount, fc_taxamount, fc_netamount |

When creating a lookup column in the maker portal, set its schema name to match the table above
(for example fc_SecurityId, not the default fc_Security), because the plugins use these exact names.

### Who does what

- Relationship Managers create settlement instructions and submit them for approval.
- Compliance approves them. The plugin blocks self-approval even for users who hold both roles.
- Approved By and Approved On are set read-only on the form and locked with column security (to configure in the solution); the plugin rejects any manual value.

### Running the calculation from the app

A "Calculate entitlements" step on Corporate Action (a Power Automate instant flow or a command-bar button) calls the bound Custom API and shows the number of entitlements and the total net amount.

### Known simplifications

- Entitlements use the holdings at the time of the call. A real custodian uses positions at the record date.
- Cash dividends only. Other corporate actions (splits, mergers, elections) are not modelled.
- The BIC check is a format check; it does not confirm the bank exists.
- The calculation runs as SYSTEM, so the Custom API's Execute Privilege must restrict who can call it, and the corporate action Status should be read-only on the form. Someone able to reset Status to Announced could run it again.
- Unit tests use public ISINs and BICs only as check-digit examples. Demo records in Dataverse use fictional names.

## Status

- Done: four onboarding plugins with 55 automated tests, deployed to a Dataverse sandbox with a model-driven app and verified there
- Done: client onboarding business process flow, security roles (Relationship Manager, Compliance, Auditor), column security profiles, views, charts and the FinCore Operations dashboard
- Written with 52 more unit tests, not yet registered: asset servicing plugins and the fc_CalculateEntitlements Custom API
- Not yet done: asset servicing tables in the solution, the Calculate entitlements flow or button, Power BI, integration

## Run the tests (Windows, .NET 10 SDK)

    dotnet test

## Running in Dataverse

Invalid LEI blocked by ValidateClientRegistration:

![Invalid LEI](docs/screenshots/invalid-lei.png)

Duplicate LEI blocked:

![Duplicate LEI](docs/screenshots/duplicate-lei.png)


Risk score calculated by CalculateClientRisk:

![Risk score](docs/screenshots/risk-score.png)


Invalid LEI also blocked when an existing client is edited:

![Invalid LEI on update](docs/screenshots/invalid-lei-update.png)


Onboarding stages cannot be skipped:

![Stage skip blocked](docs/screenshots/stage-skip-blocked.png)

Rejecting needs a reason:

![Rejection needs reason](docs/screenshots/reject-needs-reason.png)


Activated accounts are locked:

![Active is final](docs/screenshots/active-is-final.png)


Welcome task created automatically on activation:

![Welcome task](docs/screenshots/welcome-task.png)


## Dataverse solution

The unmanaged solution is unpacked in solution/FinCore365 (tables, columns, forms, model-driven app and plugin step registrations).

To rebuild it as a zip:

    pac solution pack --zipfile out\FinCore365.zip --folder solution\FinCore365 --packagetype Unmanaged


## FinCore Operations dashboard

| Onboarding by stage | Clients by risk rating |
|---|---|
| ![Onboarding by stage](docs/screenshots/dashboard-onboarding-by-stage.png) | ![Clients by risk](docs/screenshots/dashboard-clients-by-risk.png) |

| High risk clients | Active onboarding |
|---|---|
| ![High risk clients](docs/screenshots/dashboard-high-risk-clients.png) | ![Active onboarding](docs/screenshots/dashboard-active-onboarding.png) |

