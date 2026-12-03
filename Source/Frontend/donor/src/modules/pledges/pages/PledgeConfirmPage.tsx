import { useEffect, useMemo, useState } from 'react'
import { Check, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useFieldArray, useForm, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions } from '@app/components/form'
import { Fact, Grid, Heading, PageHeader, Row, Show, Stack } from '@app/components/layout'
import { Alert, Avatar, Button, Icon, PageSpinner, PrimaryCard } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { useSession } from '@app/stores/sessionStore'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { formatPhoneDisplay } from '@app/utilities/phoneFormat'
import { joinFilled } from '@app/utilities/valueConvert'
import { useConfirmPledges, usePledgeConfirmation, usePledgeDonorPhoto } from '../hooks/usePledges'
import type { PledgeConfirmFormValues } from '../types/Pledge.types'
import {
  PLEDGE_PATHS, confirmStateFromRoute, dateWithTime, eventStatusLabel, orDash, receiverOptions, toConfirmFormValues, toConfirmInput,
} from '../utils/pledgeUtils'
import { pledgeConfirmSchema } from '../validators/Pledge.validator'
import { PledgeConfirmTable } from './partials/PledgeConfirmTable'
import { PledgeEventImageTile } from './partials/PledgeEventImageTile'

const PAGE_TITLE = 'Confirm Donation'

/**
 * Confirm Donation (`/pledges/confirm`, Admin; legacy confirm-donation; the donor, event and donor type in `location.state`, back to `/pledges`
 * without them): the donor's profile (the group for a group pledge), the event (with its images) and the donor's open pledges of that type on
 * the event. The Admin types the received quantity, the estimate and the receiver (himself preselected) of the pledges received; Confirm sends
 * only those rows, shows the API's message and goes back to the list. Cancel goes back without saving.
 */
export default function PledgeConfirmPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { state: routeState } = useLocation()
  const access = useFeatureAccess(PLEDGE_PATHS.list)
  const signedInUserId = useSession((state) => state.user?.id)
  const target = useMemo(() => confirmStateFromRoute(routeState), [routeState])
  const confirmation = usePledgeConfirmation(target)
  const confirm = useConfirmPledges()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const data = confirmation.data
  const donor = data?.donor
  const photo = usePledgeDonorPhoto(target?.donorId, donor?.hasPhoto)
  const photoUrl = useObjectUrl(photo.data)
  const donorName = donor ? joinFilled([donor.lastName, donor.firstName]) : ''
  const receivers = useMemo(() => receiverOptions(data?.receivers ?? []), [data?.receivers])
  //#endregion

  //#region Form
  const { control, handleSubmit, reset, formState: { isSubmitting } } = useForm<PledgeConfirmFormValues>({ resolver: zodResolver(pledgeConfirmSchema), defaultValues: { lines: [] } })
  const { fields } = useFieldArray({ control, name: 'lines', keyName: 'fieldKey' })
  //#endregion

  //#region Effects
  /** The grid follows the loaded pledges, nothing received yet, the signed-in Admin as the receiver. */
  useEffect(() => { if (data) reset(toConfirmFormValues(data, signedInUserId)) }, [data, signedInUserId, reset])
  //#endregion

  //#region Handlers
  const handleValid = async (values: PledgeConfirmFormValues) => {
    if (!target) return
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, await confirm.mutateAsync(toConfirmInput(target.eventId, values)))
      void navigate(PLEDGE_PATHS.list)
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<PledgeConfirmFormValues>) => { notify.error(PAGE_TITLE, collectFieldErrorMessages(errors)) }

  const handleCancel = () => { void navigate(PLEDGE_PATHS.list) }
  //#endregion

  //#region Render
  if (target === undefined) return <Navigate to={PLEDGE_PATHS.list} replace />
  if (confirmation.isLoading) return <PageSpinner />

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Show when={confirmation.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(confirmation.error)}</Alert>
      </Show>
      {donor && (
        <PrimaryCard title="Donor Profile">
          <Stack gap={4}>
            <Row gap={4}>
              <Avatar name={donorName} src={photoUrl} size="lg" />
              <Heading id="txtDonorName" level={3}>{donorName}</Heading>
            </Row>
            <Grid cols={3}>
              <Show when={target.donorTypeId === 2}>
                <Fact id="txtDonorGroupName" label="Group Name" value={orDash(donor.groupName)} />
              </Show>
              <Fact id="txtDonorEmail" label="Email" value={orDash(donor.email)} />
              <Fact id="txtDonorPhoneNumber" label="Phone Number" value={formatPhoneDisplay(donor.phoneNumber)} />
              <Fact id="txtDonorAddress" label="Address" value={joinFilled([donor.physicalAddress1, donor.physicalAddress2])} />
              <Fact id="txtDonorCity" label="City" value={orDash(donor.physicalCity)} />
              <Fact id="txtDonorState" label="State" value={orDash(donor.physicalStateName)} />
              <Fact id="txtDonorCountry" label="Country" value={orDash(donor.physicalCountryName)} />
            </Grid>
          </Stack>
        </PrimaryCard>
      )}
      {data && (
        <PrimaryCard title="Event Info">
          <Stack gap={4}>
            <Grid cols={3}>
              <Fact id="txtEventName" label="Event Name" value={orDash(data.event.eventName)} />
              <Fact id="txtEventPostedBy" label="Posted By" value={orDash(data.event.organizationName)} />
              <Fact id="txtEventStatus" label="Status" value={eventStatusLabel(data.event.statusId)} />
              <Fact id="txtEventStart" label="Start Date" value={dateWithTime(data.event.startDate, data.event.startTime)} />
              <Fact id="txtEventEnd" label="End Date" value={dateWithTime(data.event.endDate, data.event.endTime)} />
              <Fact id="txtEventLocation" label="Location" value={orDash(data.event.location)} />
            </Grid>
            <Show when={data.imageIds.length > 0}>
              <Grid cols={3}>
                {data.imageIds.map((imageId, index) => (
                  <PledgeEventImageTile key={imageId} eventId={data.event.eventId} imageId={imageId} caption={`Image ${String(index + 1)}`} />
                ))}
              </Grid>
            </Show>
          </Stack>
        </PrimaryCard>
      )}
      {data && (
        <Form id="formConfirmDonation" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE}>
          <PledgeConfirmTable
            control={control}
            fields={fields}
            receivers={receivers}
            footer={(
              <FormActions variant="footer">
                <Show when={access.canWrite}>
                  <Button id="btnConfirmDonation" type="submit" variant="primary" startIcon={<Icon as={Check} />} loading={isSubmitting}>Confirm</Button>
                </Show>
                <Button id="btnCancelConfirmDonation" variant="outline" startIcon={<Icon as={X} />} onClick={handleCancel}>Cancel</Button>
              </FormActions>
            )}
          />
        </Form>
      )}
    </Stack>
  )
  //#endregion
}
