import { useState } from 'react'
import { Pencil, Trash2, UploadCloud } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { FileDropzone } from '@app/components/formControls'
import { Grid, PageHeader, PagePanel, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Avatar, Button, ConfirmDialog, Icon, PageSpinner, SecondaryCard } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { formatPhoneDisplay } from '@app/utilities/inputFormat'
import { useProfile, useProfilePhoto, useRemovePhoto, useUploadPhoto } from '../hooks/useProfile'
import { addressLine, profileFullName } from '../utils/profileUtils'
import { PROFILE_FILE_LIMITS } from '../validators/Profile.validator'
import { ChangePasswordCard } from './partials/ChangePasswordCard'
import { ContactDetailsModal } from './partials/ContactDetailsModal'
import { SignatureCard } from './partials/SignatureCard'

const PAGE_TITLE = 'My Profile'

/**
 * My Profile (legacy `user-profile`, the account menu's "Profile"): the photo with upload and remove, the account (name, e-mail, role, diocese; read
 * only, the name and e-mail are kept by the administrator), the contact details with the edit dialog, the signature card (uploaded and removed by
 * its own calls, printed on certificates) and the change password card. The legacy
 * Donation / Event / Award figures were constants and are dropped.
 */
export default function ProfilePage() {
  //#region Hooks
  const profile = useProfile()
  const photo = useProfilePhoto(profile.data?.hasPhoto)
  const photoUrl = useObjectUrl(photo.data)
  const upload = useUploadPhoto()
  const remove = useRemovePhoto()
  //#endregion

  //#region States
  const [files, setFiles] = useState<File[]>([])
  const [editing, setEditing] = useState(false)
  const [confirmRemove, setConfirmRemove] = useState(false)
  //#endregion

  //#region Functions
  const data = profile.data
  const name = data ? profileFullName(data) : ''
  //#endregion

  //#region Handlers
  const uploadPhoto = () => {
    const file = files[0]
    if (!file) return
    upload.mutate(file, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setFiles([]) },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }

  const removePhoto = () => {
    remove.mutate(undefined, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setConfirmRemove(false) },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setConfirmRemove(false) },
    })
  }
  //#endregion

  //#region Render
  if (profile.isLoading) return <PageSpinner />
  if (profile.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(profile.error)}</Alert>
  if (!data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(profile.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <PagePanel>
        <SecondaryCard title="Account Information">
          <Stack gap={4}>
            <Row gap={4} wrap>
              <Avatar name={name || 'User'} src={photoUrl} size="lg" />
              <Stack gap={1}>
                <Text id="txtProfileName" size="md" weight="semibold">{name}</Text>
                <Text id="txtProfileEmail" tone="muted">{data.email}</Text>
                <Text id="txtProfileRole" tone="muted">{data.roleName}</Text>
                <Show when={data.dioceseName}>
                  <Text id="txtProfileDiocese" tone="muted">{data.dioceseName}</Text>
                </Show>
              </Stack>
            </Row>
            <FileDropzone id="filePhoto" label="Upload Photo" value={files} onChange={setFiles} extensions={PROFILE_FILE_LIMITS.extensions} maxSizeMb={PROFILE_FILE_LIMITS.maxSizeMb} onReject={(message) => { notify.warning(PAGE_TITLE, message) }} />
            <Row gap={2} wrap>
              <Show when={files.length > 0}>
                <Button id="btnUploadPhoto" startIcon={<Icon as={UploadCloud} />} loading={upload.isPending} onClick={uploadPhoto}>Upload Photo</Button>
              </Show>
              <Show when={data.hasPhoto}>
                <Button id="btnRemovePhoto" variant="outline" startIcon={<Icon as={Trash2} />} onClick={() => { setConfirmRemove(true) }}>Remove Photo</Button>
              </Show>
            </Row>
          </Stack>
        </SecondaryCard>
        <SecondaryCard title="Contact Details" actions={<Button id="btnEditContact" variant="outline" startIcon={<Icon as={Pencil} />} onClick={() => { setEditing(true) }}>Edit Contact Details</Button>}>
          <Grid cols={2}>
            <Stack gap={1}>
              <Text weight="semibold">Mobile Number</Text>
              <Text id="txtProfileMobile" tone="muted">{formatPhoneDisplay(data.mobile) || '-'}</Text>
            </Stack>
            <Stack gap={1}>
              <Text weight="semibold">Address</Text>
              <Text id="txtProfileAddress" tone="muted">{addressLine([data.addressLine1, data.addressLine2, data.city, data.stateName, data.zipCode, data.countryName])}</Text>
            </Stack>
            <Stack gap={1}>
              <Text weight="semibold">Mailing Address</Text>
              <Text id="txtProfileMailingAddress" tone="muted">{data.mailingSameAsAddress ? 'Same As Address' : addressLine([data.mailingAddressLine1, data.mailingAddressLine2, data.mailingCity, data.mailingStateName, data.mailingZipCode, data.mailingCountryName])}</Text>
            </Stack>
          </Grid>
        </SecondaryCard>
        <SignatureCard pageTitle={PAGE_TITLE} />
        <ChangePasswordCard pageTitle={PAGE_TITLE} />
      </PagePanel>
      <ContactDetailsModal profile={data} open={editing} pageTitle={PAGE_TITLE} onClose={() => { setEditing(false) }} />
      <ConfirmDialog
        id="dlgRemovePhoto"
        open={confirmRemove}
        title="Remove Photo"
        message="Are you sure to remove your Photo? This cannot be undone."
        confirmLabel="Remove"
        tone="danger"
        loading={remove.isPending}
        onConfirm={removePhoto}
        onCancel={() => { setConfirmRemove(false) }}
      />
    </Stack>
  )
  //#endregion
}
