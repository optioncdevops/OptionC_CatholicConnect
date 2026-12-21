import { Fact, Grid, Stack } from '@app/components/layout'
import { Badge, SecondaryCard } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { formatPhoneDisplay } from '@app/utilities/inputFormat'
import { joinFilled } from '@app/utilities/valueConvert'
import type { InstitutionDetail } from '../../types/Institution.types'
import { ownerLabel, ownerTone, statusLabel } from '../../utils/institutionUtils'

export interface InstitutionProfileTabProps {
  institution: InstitutionDetail
}

/**
 * The Profile tab (prototype page 4): the owner fields (changed with Edit on the page header when the diocese owns the institution) and the fields the institution keeps itself
 * (decision IN22: read only here; filled in the institution portal from phase IN2).
 */
export function InstitutionProfileTab({ institution }: InstitutionProfileTabProps) {
  //#region Render
  return (
    <Stack gap={6}>
      <SecondaryCard id="cardInstitutionOwnerFields" title="Owner Fields">
        <Grid cols={3}>
          <Fact id="txtInstitutionName" label="Institution Name" value={institution.name} />
          <Fact id="txtInstitutionCode" label="Code" value={institution.code} />
          <Fact id="txtInstitutionType" label="Type" value={institution.institutionTypeName} />
          <Fact id="txtInstitutionOwner" label="Owned By" value={<Badge tone={ownerTone(institution.sponsorKind)}>{ownerLabel(institution.sponsorKind, institution.ownerName)}</Badge>} />
          <Fact id="txtInstitutionParish" label="Parish It Lies In" value={institution.locatedInParishName} />
          <Fact id="txtInstitutionEstablishedOn" label="Established On" value={formatDate(institution.establishedOn)} />
          <Fact id="txtInstitutionRecognitionOn" label="Catholic Recognition On" value={formatDate(institution.catholicRecognitionOn)} />
          <Fact id="txtInstitutionStatus" label="Status" value={<Badge tone={institution.isActive ? 'success' : 'neutral'} dot>{statusLabel(institution.isActive, institution.closedOn)}</Badge>} />
          <Fact id="txtInstitutionClosedReason" label="Closed Reason" value={institution.closedReason} multiline />
        </Grid>
      </SecondaryCard>
      <SecondaryCard id="cardInstitutionOwnFields" title="Kept By The Institution">
        <Grid cols={3}>
          <Fact id="txtInstitutionAddress" label="Address" value={joinFilled([institution.addressLine1, institution.addressLine2, institution.city, institution.stateName, institution.zipCode, institution.countryName])} />
          <Fact id="txtInstitutionPhone" label="Phone" value={formatPhoneDisplay(institution.phone)} />
          <Fact id="txtInstitutionEmail" label="Email" value={institution.email} />
          <Fact id="txtInstitutionWebsite" label="Website" value={institution.website} />
          <Fact id="txtInstitutionMotto" label="Motto" value={institution.motto} />
          <Fact id="txtInstitutionStaffCount" label="Current Staff" value={institution.staffCount} />
          <Fact id="txtInstitutionDocumentCount" label="Documents" value={institution.documentCount} />
          <Fact id="txtInstitutionVision" label="Vision" value={institution.vision} multiline />
          <Fact id="txtInstitutionMission" label="Mission" value={institution.mission} multiline />
        </Grid>
      </SecondaryCard>
    </Stack>
  )
  //#endregion
}
