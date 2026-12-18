import { Fact, Grid, PagePanel, Stack, Text } from '@app/components/layout'
import { RichTextView, SecondaryCard } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { formatPhoneDisplay, formatUsPhone, formatUsZip } from '@app/utilities/inputFormat'
import { toLandlineView } from '../../utils/dioceseUtils'
import type { DioceseOptions, DioceseProfile, LookupOption } from '../../types/Diocese.types'

export interface DioceseDetailsViewProps {
  profile: DioceseProfile
  options: DioceseOptions
}

/** The name of a list entry by its id; nothing when the id is empty or no longer in the list. */
const nameOf = (list: readonly LookupOption[], id: number | null): string | undefined => list.find((item) => item.id === id)?.name

/**
 * The diocese details as a read-only page (the view-page standard, F-28): one main card (`PagePanel`, which takes the page title) and one sub card (`SecondaryCard`) per section,
 * each showing all the details of that section as a label over its value. Edit on the page header switches the page to the form.
 */
export function DioceseDetailsView({ profile, options }: DioceseDetailsViewProps) {
  //#region Render
  const { bishops, priests, countries, states } = options
  return (
    <PagePanel>
      <SecondaryCard id="cardBasicInformation" title="Basic Information">
        <Stack gap={4}>
          <Grid cols={4}>
            <Fact id="txtCode" label="Diocese Id" value={profile.code} />
            <Fact id="txtName" label="Diocese Name" value={profile.name} />
            <Fact id="txtStartDate" label="Start Date" value={formatDate(profile.startedOn)} />
            <Fact id="txtEstablishmentDate" label="Establishment Date" value={formatDate(profile.establishedOn)} />
            <Fact id="txtBishop" label="Bishop" value={nameOf(bishops, profile.bishopId)} />
            <Fact id="txtBishopSecretary" label="Bishop's Secretary" value={nameOf(priests, profile.bishopSecretaryId)} />
            <Fact id="txtVicarGeneral" label="Vicar General" value={nameOf(priests, profile.vicarGeneralId)} />
            <Fact id="txtAdministrator" label="Administrator" value={nameOf(bishops, profile.administratorId)} />
          </Grid>
          <Fact id="txtMotto" label="Motto" value={profile.motto} multiline />
        </Stack>
      </SecondaryCard>

      <SecondaryCard id="cardAddressDetails" title="Address & Contact">
        <Grid cols={4}>
          <Fact id="txtAddressLine1" label="Address Line 1" value={profile.addressLine1} />
          <Fact id="txtAddressLine2" label="Address Line 2" value={profile.addressLine2} />
          <Fact id="txtCountry" label="Country" value={nameOf(countries, profile.countryId)} />
          <Fact id="txtState" label="State" value={nameOf(states, profile.stateId)} />
          <Fact id="txtCity" label="City" value={profile.city} />
          <Fact id="txtZipCode" label="Zip Code" value={formatUsZip(profile.zipCode)} />
          <Fact id="txtEmail" label="Email" value={profile.email} />
          <Fact id="txtMobileNumber" label="Mobile Number" value={formatUsPhone(profile.mobile)} />
          <Fact id="txtLandlineNumber" label="Landline Number" value={toLandlineView(profile.landlineCountryCode, profile.phone)} />
          <Fact id="txtFax" label="Fax" value={formatPhoneDisplay(profile.fax)} />
          <Fact id="txtWebsite" label="Website" value={profile.website} />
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
