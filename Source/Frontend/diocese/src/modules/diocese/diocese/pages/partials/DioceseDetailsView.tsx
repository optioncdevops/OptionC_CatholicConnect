import type { ReactNode } from 'react'
import { Fact, Grid, PagePanel, Row, Show, Stack, Text } from '@app/components/layout'
import { Button, RichTextView, SecondaryCard, TextLink } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { formatPhoneDisplay, formatUsPhone, formatUsZip } from '@app/utilities/inputFormat'
import { LeadershipHistoryCard } from './LeadershipHistoryCard'
import { toLandlineView, toTelHref } from '../../utils/dioceseUtils'
import type { DioceseOptions, DioceseProfile, LookupOption } from '../../types/Diocese.types'

export interface DioceseDetailsViewProps {
  profile: DioceseProfile
  options: DioceseOptions
  /** The page title, the title of the toasts of the leadership history. */
  pageTitle: string
  /** Whether the user may edit: only then does a value that is not added offer the Add button. */
  canWrite: boolean
  /** Opens the form on the control with this id (the Add button of a value that is not added). */
  onAdd: (controlId: string) => void
}

/** The name of a list entry by its id; nothing when the id is empty or no longer in the list. */
const nameOf = (list: readonly LookupOption[], id: number | null): string | undefined => list.find((item) => item.id === id)?.name

/** A phone number as a link that dials it; the plain text when it holds no digit, and nothing when it is empty. */
const phoneLink = (id: string, text: string): ReactNode => {
  const href = toTelHref(text)
  return text === '' || href === undefined ? text : <TextLink id={id} href={href}>{text}</TextLink>
}

/**
 * The diocese details as a read-only page (the view-page standard, F-28): one main card (`PagePanel`, which takes the page title) and one sub card (`SecondaryCard`) per section,
 * each showing all the details of that section as a label over its value (Basic Information, Leadership, Address & Contact, History & Notes). Edit on the page header switches the page to the form. In Basic Information and Leadership a value that is not added
 * reads "Not added", with an Add button that opens the form on that field; the email, the phone numbers and the website are links.
 */
export function DioceseDetailsView({ profile, options, pageTitle, canWrite, onAdd }: DioceseDetailsViewProps) {
  //#region Functions
  const { bishops, priests, countries, states } = options
  /** A value that is not added: "Not added", and the Add button of its field when the user may edit. */
  const notAdded = (label: string, controlId: string): ReactNode => (
    <Row gap={2} align="center">
      <Text as="span" tone="muted">Not added</Text>
      <Show when={canWrite}>
        <Button id={`btnAdd${controlId.slice(3)}`} variant="ghost" size="xs" aria-label={`Add ${label}`} onClick={() => { onAdd(controlId) }}>Add</Button>
      </Show>
    </Row>
  )
  const mobile = formatUsPhone(profile.mobile)
  const landline = toLandlineView(profile.landlineCountryCode, profile.phone)
  //#endregion

  //#region Render
  return (
    <PagePanel>
      <SecondaryCard id="cardBasicInformation" title="Basic Information">
        <Stack gap={4}>
          <Grid cols={4}>
            <Fact id="txtCode" label="Diocese Id" value={profile.code} />
            <Fact id="txtName" label="Diocese Name" value={profile.name || notAdded('Diocese Name', 'txtName')} />
            <Fact id="txtStartDate" label="Start Date" value={profile.startedOn ? formatDate(profile.startedOn) : notAdded('Start Date', 'dtpStartDate')} />
            <Fact id="txtEstablishmentDate" label="Establishment Date" value={profile.establishedOn ? formatDate(profile.establishedOn) : notAdded('Establishment Date', 'dtpEstablishmentDate')} />
          </Grid>
          <Fact id="txtMotto" label="Motto" value={profile.motto || notAdded('Motto', 'txtMotto')} multiline />
        </Stack>
      </SecondaryCard>

      <SecondaryCard id="cardLeadership" title="Leadership">
        <Grid cols={4}>
          <Fact id="txtBishop" label="Bishop" value={nameOf(bishops, profile.bishopId) ?? notAdded('Bishop', 'ddlBishop')} />
          <Fact id="txtBishopSecretary" label="Bishop's Secretary" value={nameOf(priests, profile.bishopSecretaryId) ?? notAdded("Bishop's Secretary", 'ddlBishopSecretary')} />
          <Fact id="txtVicarGeneral" label="Vicar General" value={nameOf(priests, profile.vicarGeneralId) ?? notAdded('Vicar General', 'ddlVicarGeneral')} />
          <Fact id="txtAdministrator" label="Administrator" value={nameOf(bishops, profile.administratorId) ?? notAdded('Administrator', 'ddlAdministrator')} />
        </Grid>
      </SecondaryCard>

      <LeadershipHistoryCard pageTitle={pageTitle} />

      <SecondaryCard id="cardAddressDetails" title="Address & Contact">
        <Grid cols={4}>
          <Fact id="txtAddressLine1" label="Address Line 1" value={profile.addressLine1} />
          <Fact id="txtAddressLine2" label="Address Line 2" value={profile.addressLine2} />
          <Fact id="txtCountry" label="Country" value={nameOf(countries, profile.countryId)} />
          <Fact id="txtState" label="State" value={nameOf(states, profile.stateId)} />
          <Fact id="txtCity" label="City" value={profile.city} />
          <Fact id="txtZipCode" label="Zip Code" value={formatUsZip(profile.zipCode)} />
          <Fact id="txtEmail" label="Email" value={profile.email ? <TextLink id="lnkEmail" href={`mailto:${profile.email}`}>{profile.email}</TextLink> : undefined} />
          <Fact id="txtMobileNumber" label="Mobile Number" value={phoneLink('lnkMobileNumber', mobile)} />
          <Fact id="txtLandlineNumber" label="Landline Number" value={phoneLink('lnkLandlineNumber', landline)} />
          <Fact id="txtFax" label="Fax" value={formatPhoneDisplay(profile.fax)} />
          <Fact id="txtWebsite" label="Website" value={profile.website ? <TextLink id="lnkWebsite" href={profile.website}>{profile.website}</TextLink> : undefined} />
        </Grid>
      </SecondaryCard>

      <SecondaryCard id="cardHistoryAndNotes" title="History & Notes">
        <Stack gap={4}>
          <Stack gap={1}>
            <Text weight="bold">History</Text>
            <RichTextView id="txtHistory" value={profile.history} />
          </Stack>
          <Stack gap={1}>
            <Text weight="bold">Notes</Text>
            <RichTextView id="txtNotes" value={profile.notes} />
          </Stack>
        </Stack>
      </SecondaryCard>
    </PagePanel>
  )
  //#endregion
}
