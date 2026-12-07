# Demo organisation (Donor)

`seed-demo-organization.sql` creates **Demo Org** on the development database `optionccom_ed`: one Admin, six donors (one deactivated) and data on every Donor page. Everyone in it is fictional, and every e-mail is on `demo.catholicconnect.local`. Never run it on Pilot or Live.

## What it creates

The script calls the same stored procedures the API calls, so the rows are what the app itself would write.

**Organisation and accounts**
- The organisation and its first Admin: `ParishAcutis.usp_Organization_Manage` 1. The organisation shows in CHMS > Organizations.
- The donors: Add Donor. Luke Brennan is deactivated, so he cannot sign in.

**Admin pages**
- Categories: three Active, plus Missions Abroad, which is Inactive.
- Events: two past, one running and three upcoming. Four are fund-raising; two have items to pledge.
- Event Settings.
- In Hand: cash, gift, check, and a family-group cash gift.
- Pledges, from three donors.
- Surveys: the survey settings, the organisation's default survey, an event survey for the Winter Coat Drive, and three answers.
- Feedback: three items, one with an Admin reply.

**Donor pages**
- Groups: the Lopez Family and Choir Friends. Maria's invitation to Choir Friends stays pending.
- The Winter Coat Drive referral chain Maria → Anna → Peter, for Invited Tree View and the Giving Tree report.
- The Christmas Food Drive shared to the Lopez Family.
- Wishlists.
- Online gifts:
  - 14 funded gifts spread over the last 95 days, by card and eCheck;
  - 1 rejected gift (Failed Donation);
  - a monthly schedule (My Giving > Recurring);
  - a money pledge.
- A subscription history for John.

**Not created**
- Payment is not configured: no MattMoney organisation. Online giving answers that payments are not set up, and My Payment Methods stays empty. To configure it, use CHMS > Organizations > Payment Settings with the organisation's own MattMoney id. Never use org 1040's.

## How to run

All accounts share one password, set when you run the script. Choose one of 8 or more characters with no single quote, and keep it out of every file.

```powershell
$env:SQLCMDPASSWORD = '<the SQL login password>'
$env:DEMO_PASSWORD  = '<the demo accounts password>'
sqlcmd -C -I -b -S <server> -U <login> -d optionccom_ed -v DEMO_PASSWORD="$env:DEMO_PASSWORD" -i seed-demo-organization.sql
```

The script can be run again safely. If an organisation named `Demo Org` already exists, it changes nothing and prints that organisation's id. A failed run rolls everything back, because the script is one transaction.

## Accounts

| Role | Name | E-mail |
|---|---|---|
| Admin | Demo Admin | admin@demo.catholicconnect.local |
| Donor | Maria Lopez | maria.lopez@demo.catholicconnect.local |
| Donor | John Carter | john.carter@demo.catholicconnect.local |
| Donor | Grace Kim | grace.kim@demo.catholicconnect.local |
| Donor | Peter Okafor | peter.okafor@demo.catholicconnect.local |
| Donor | Anna Novak | anna.novak@demo.catholicconnect.local |
| Donor (inactive) | Luke Brennan | luke.brennan@demo.catholicconnect.local |

The password is the one given at run time. An administrator can read it with `dbo.fn_PasswordDecrypt`.
