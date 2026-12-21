import { Fact, Grid, Stack } from '@app/components/layout'
import { Badge, RichTextView, SecondaryCard } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { joinFilled } from '@app/utilities/valueConvert'
import type { CongregationPresenceDetail } from '../../types/Congregation.types'
import { CANONICAL_RIGHT_OPTIONS, INSTITUTE_FORM_OPTIONS, PRESENCE_STATUS_OPTIONS, clericalText, statusText } from '../../utils/congregationUtils'

export interface CongregationProfileTabProps {
  presence: CongregationPresenceDetail
}

/** The Profile tab: the card of the master (read only; Acutis keeps it) and the congregation in the diocese (edited with the Edit button of the page). */
export function CongregationProfileTab({ presence }: CongregationProfileTabProps) {
  //#region Render
  return (
    <Stack gap={6}>
      <SecondaryCard id="cardCongregationMaster" title="Congregation">
        <Grid cols={3}>
          <Fact id="txtCongregationName" label="Name" value={presence.congregationName} />
          <Fact id="txtCongregationAbbreviation" label="Abbreviation" value={presence.abbreviation} />
          <Fact id="txtCanonicalRight" label="Canonical Right" value={statusText(CANONICAL_RIGHT_OPTIONS, presence.canonicalRight)} />
          <Fact id="txtInstituteForm" label="Form" value={statusText(INSTITUTE_FORM_OPTIONS, presence.instituteForm)} />
          <Fact id="txtClerical" label="Clerical or Lay" value={clericalText(presence.isClerical)} />
          <Fact id="txtHomeDiocese" label="Home Diocese" value={presence.homeDioceseName} />
          <Fact id="txtFounder" label="Founder" value={presence.founder} />
          <Fact id="txtFounded" label="Founded" value={joinFilled([presence.foundedPlace, presence.foundedYear === null ? null : String(presence.foundedYear)])} />
          <Fact id="txtFeastDay" label="Feast Day" value={presence.feastDay} />
          <Fact id="txtGeneralate" label="Generalate" value={joinFilled([presence.generalateAddress, presence.generalateCity, presence.generalateCountryName])} />
          <Fact id="txtWebsite" label="Website" value={presence.website} />
          <Fact id="txtCharism" label="Charism" value={presence.charism} multiline />
        </Grid>
      </SecondaryCard>
      <SecondaryCard id="cardCongregationPresence" title="In The Diocese">
        <Grid cols={3}>
          <Fact id="txtProvince" label="Province" value={presence.provinceName} />
          <Fact id="txtArrivedOn" label="Arrived On" value={formatDate(presence.arrivedOn)} />
          <Fact id="txtStatus" label="Status" value={<Badge tone={presence.status === 1 ? 'success' : 'neutral'} dot>{statusText(PRESENCE_STATUS_OPTIONS, presence.status)}</Badge>} />
          <Fact id="txtWithdrawnOn" label="Withdrawn On" value={formatDate(presence.withdrawnOn)} />
          <Fact id="txtAgreementSignedOn" label="Agreement Signed On" value={formatDate(presence.agreementSignedOn)} />
          <Fact id="txtAgreementValidTo" label="Agreement Valid To" value={formatDate(presence.agreementValidTo)} />
          <Fact id="txtContactName" label="Contact Name" value={presence.contactName} />
          <Fact id="txtContactEmail" label="Contact Email" value={presence.contactEmail} />
          <Fact id="txtContactPhone" label="Contact Phone" value={presence.contactPhone} />
          <Fact id="txtHouseCount" label="Houses" value={String(presence.houseCount)} />
          <Fact id="txtMemberCount" label="Members" value={String(presence.memberCount)} />
          <Fact id="txtAwayNowCount" label="Away Now" value={String(presence.awayNowCount)} />
          <Fact id="txtWorkCount" label="Institutions" value={String(presence.workCount)} />
          <Fact id="txtParishCount" label="Current Parishes" value={String(presence.parishCount)} />
          <Fact id="txtDocumentCount" label="Documents" value={String(presence.documentCount)} />
        </Grid>
      </SecondaryCard>
      <SecondaryCard id="cardCongregationNotes" title="Notes">
        <RichTextView id="txtNotes" value={presence.notes} emptyText="No notes recorded." />
      </SecondaryCard>
    </Stack>
  )
  //#endregion
}
