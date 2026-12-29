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

## Status

- Done: four plugins with 55 automated tests
- Deployed to a Dataverse sandbox with a model-driven app; all four plugins verified there. Not yet done: business process flow, Power Automate, Power BI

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

![Dashboard](docs/screenshots/dashboard-overview.png)


## FinCore Operations dashboard

| Onboarding by stage | Clients by risk rating |
|---|---|
| ![Onboarding by stage](docs/screenshots/dashboard-onboarding-by-stage.png) | ![Clients by risk](docs/screenshots/dashboard-clients-by-risk.png) |

| High risk clients | Active onboarding |
|---|---|
| ![High risk clients](docs/screenshots/dashboard-high-risk-clients.png) | ![Active onboarding](docs/screenshots/dashboard-active-onboarding.png) |

