import { errorMessage } from '@app/api/unwrapEnvelope'
import { Fact, Grid, Heading, Row, Show, Stack } from '@app/components/layout'
import { Alert, Avatar, Modal, PageSpinner, SecondaryCard } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { formatDate } from '@app/utilities/dateFormat'
import { formatPhoneMask } from '@app/utilities/phoneFormat'
import { joinFilled } from '@app/utilities/valueConvert'
import { DonorHistory } from '../../components/DonorHistory'
import { useDonor, useDonorPhoto } from '../../hooks/useDonors'
import { donorName, genderLabel } from '../../utils/donorUtils'

interface DonorDetailsModalProps {
  /** The donor shown; `undefined` closes the dialog. */
  donorId: number | undefined
  pageTitle: string
  onClose: () => void
}

/** The read-only details of one donor (legacy View modal): photo, personal details, both addresses, background and My History. */
export function DonorDetailsModal({ donorId, pageTitle, onClose }: DonorDetailsModalProps) {
  const donor = useDonor(donorId)
  const photo = useDonorPhoto(donorId, donor.data?.hasPhoto)
  const photoUrl = useObjectUrl(photo.data)
  const data = donor.data

  return (
    <Modal id="dlgDonorDetails" open={donorId !== undefined} onClose={onClose} title="Donor Details" size="full">
      <Show when={donor.isLoading}>
        <PageSpinner />
      </Show>
      <Show when={donor.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(donor.error)}</Alert>
      </Show>
      {data && (
        <Stack gap={3}>
          <Row gap={3}>
            <Avatar name={donorName(data)} src={photoUrl} size="lg" />
            <Heading level={3}>{donorName(data)}</Heading>
          </Row>
          <SecondaryCard id="cardDonorPersonalDetails" title="Personal Details">
            <Grid cols={4} gap={3}>
              <Fact id="txtDetailEmail" label="Email" value={data.email} />
              <Fact id="txtDetailPhoneNumber" label="Phone Number" value={formatPhoneMask(data.phoneNumber)} />
              <Fact id="txtDetailHomeNumber" label="Home Number" value={formatPhoneMask(data.homeNumber)} />
              <Fact id="txtDetailWorkNumber" label="Work Number" value={formatPhoneMask(data.workNumber)} />
              <Fact id="txtDetailGender" label="Gender" value={genderLabel(data.gender)} />
              <Fact id="txtDetailDateOfBirth" label="Date Of Birth" value={data.dateOfBirth ? formatDate(data.dateOfBirth) : undefined} />
            </Grid>
          </SecondaryCard>
          <Grid cols="pair-lg" gap={3}>
            <SecondaryCard id="cardDonorPhysicalAddress" title="Physical Address">
              <Fact id="txtDetailPhysicalAddress" label="Address" value={joinFilled([data.physicalAddress1, data.physicalAddress2, data.physicalCity, data.physicalStateName, data.physicalZipCode, data.physicalCountryName])} />
            </SecondaryCard>
            <SecondaryCard id="cardDonorMailingAddress" title="Mailing Address">
              <Fact
                id="txtDetailMailingAddress"
                label="Address"
                value={data.sameAsPhysicalAddress
                  ? 'Same As Physical Address'
                  : joinFilled([data.mailingAddress1, data.mailingAddress2, data.mailingCity, data.mailingStateName, data.mailingZipCode, data.mailingCountryName])}
              />
            </SecondaryCard>
          </Grid>
          <Grid cols="pair-xl" gap={3}>
            <SecondaryCard id="cardDonorBackground" title="Background">
              <Grid cols={4} gap={3}>
                <Fact id="txtDetailEducationLevel" label="Education Level" value={data.educationLevel} />
                <Fact id="txtDetailCollegeAttended" label="College Attended" value={data.collegeAttended} />
                <Fact id="txtDetailHighSchoolAttended" label="High School Attended" value={data.highSchoolAttended} />
                <Fact id="txtDetailOccupation" label="Occupation" value={data.occupation} />
                <Fact id="txtDetailInterests" label="Interests" value={data.interests} multiline />
              </Grid>
            </SecondaryCard>
            <SecondaryCard id="cardDonorHistory" title="My History">
              <DonorHistory donor={data} />
            </SecondaryCard>
          </Grid>
        </Stack>
      )}
    </Modal>
  )
}
