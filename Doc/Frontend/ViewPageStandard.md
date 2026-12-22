# View page standard

The layout every read-only (view) page follows (rule F-32 of the frontend standards, owner instruction 2026-12-17). It applies to a page that shows a record and gives no form: Diocese Details (before Edit), Parish Profile, Institution Details, Congregation and Member details, Catholic School Details, Circular, Event, News and Newsletter views, Meeting Details, Ministry Group Details, Custom Report view.

## The rule

1. **One main card per page: `PagePanel`.** It takes the page title (`PageHeader`) as its top band, so the title and the content read as one panel. Nothing else sits on the page background, and there is never a second main card.
2. **One sub card per section: `SecondaryCard`, stacked one under the other at full width.** Sub cards are never placed side by side (no `Grid cols="2-1"` of cards, no card at the side of another); a section that is short still gets its own full-width card. Inside a sub card the details are a `Grid` of four columns (`cols={4}`), so every section reads the same way.
   Each sub card has a plain Title Case title and shows **all** the details of its section. A page that is a tab page (Institution, Congregation, Member) uses the same sub cards inside the page panel under the tabs.
3. **A detail is a `Fact`** (label over value, `-` when empty) in a `Grid`; a long text uses `multiline`; a rich text uses `RichTextView` under a bold `Text` label. No raw HTML, no `className`.
4. **A table inside a sub card** is a `DataTable` with `level="secondary"`; a card never contains a card of the same level.
5. **Edit is a button on the page header** (right side, Read/Write only). A page that edits in place (Diocese Details) swaps the sub cards for the form on Edit, and Save or Cancel returns to the sub cards.
6. **Labels name the module**: "Parish Id", "Parish Name", "Deanery Id", "Diocese Id", not a bare "Id" or "Name".

## Skeleton

```tsx
<Stack gap={6}>
  <PageHeader id="txtPageTitle" title={PAGE_TITLE} actions={...} />
  <PagePanel>
    <SecondaryCard id="cardBasicInformation" title="Basic Information">
      <Grid cols={4}>
        <Fact id="txtCode" label="Parish Id" value={parish.code} />
        ...
      </Grid>
    </SecondaryCard>
    <SecondaryCard id="cardAddress" title="Address & Contact">...</SecondaryCard>
  </PagePanel>
</Stack>
```

## Where it is applied

`diocese` app: `DioceseDetailsView`, `ParishProfilePage` (Basic Information, Clergy, Contact, Address, User Account, History, each full width), `InstitutionDetailPage` (and its Profile tab), `CongregationDetailPage` (Profile tab), `CongregationMemberPage` (Person card), `CatholicSchoolDetailsPage`, `MeetingDetailPage`, `MinistryGroupDetailPage`, `CustomReportViewPage`, `CircularViewPage`, `EventViewPage`, `NewsViewPage`, `NewsletterViewPage`, `AnnouncementViewPage`. The Communication view pages (Event, News, Circular, Newsletter, Announcement) are built, in the `diocese` app only, with the diocese-only `ui/RecordView.tsx` (`RecordHero`, `IconFact`, `RecordSection`, `CollapsibleCard`: the Event Details style) inside the same one-panel layout (`.claude/architecture/Diocese/frontend.md` section 5). View modals (a small `Fact` list in a dialog) and import result views are not pages and are not covered.
