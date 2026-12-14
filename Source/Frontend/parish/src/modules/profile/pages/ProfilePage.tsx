import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { Pencil, ShieldCheck, Trash2, UploadCloud } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { FileDropzone } from '@app/components/formControls'
import { Grid, PageHeader, PagePanel, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Avatar, Button, SecondaryCard, ConfirmDialog, Icon, PageSpinner } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { useSession } from '@app/stores/sessionStore'
import { useMemberProfile, useProfile, useProfilePhoto, useRemovePhoto, useUploadPhoto } from '../hooks/useProfile'
import { ACCOUNT_SECURITY_PATH, PROFILE_MEMBER_ROLE_ID, addressLine, profileFullName } from '../utils/profileUtils'
import { PROFILE_FILE_LIMITS } from '../validators/Profile.validator'
import { ContactDetailsModal } from './partials/ContactDetailsModal'
import { MemberProfileView } from './partials/MemberProfileView'
import { SignatureCard } from './partials/SignatureCard'

const PAGE_TITLE = 'My Profile'

/**
 * My Profile (legacy `user-profile`, the account menu's "Profile"): the photo with upload and remove, the account (name, e-mail, role, parish; read
 * only, the name and e-mail are kept by the administrator), the contact details with the edit dialog, the signature card (uploaded and removed by
 * its own calls, printed on certificates; hidden for a member, whom the API refuses) and the link to Account & Security (change password, privacy). The legacy
 * Donation / Event / Award figures were constants and are dropped; the date of birth comes with the member record of phase 3. A member (role 10) linked to a
 * member record sees the member view instead of the account and contact cards (script 885): the member's photo, details, family and parish, read only
 * unless General Settings lets the member update the mobile number, e-mail and photo.
 */
export default function ProfilePage() {
  //#region Hooks
  const navigate = useNavigate()
  const profile = useProfile()
  const photo = useProfilePhoto(profile.data?.hasPhoto)
  const photoUrl = useObjectUrl(photo.data)
  const upload = useUploadPhoto()
  const remove = useRemovePhoto()
  const roleId = useSession((state) => state.user?.roleId)
  const isMember = roleId === PROFILE_MEMBER_ROLE_ID
  const memberProfile = useMemberProfile(isMember)
  //#endregion

  //#region States
  const [files, setFiles] = useState<File[]>([])
  const [editing, setEditing] = useState(false)
  const [confirmRemove, setConfirmRemove] = useState(false)
  //#endregion

  //#region Functions
  const data = profile.data
  const name = data ? profileFullName(data) : ''
  const member = memberProfile.data?.member ?? null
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
  if (profile.isLoading || (isMember && memberProfile.isLoading)) return <PageSpinner />
  if (profile.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(profile.error)}</Alert>
  if (isMember && memberProfile.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(memberProfile.error)}</Alert>
  if (!data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(profile.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} actions={<Button id="btnAccountSecurity" variant="outline" startIcon={<Icon as={ShieldCheck} />} onClick={() => { void navigate(ACCOUNT_SECURITY_PATH) }}>Account & Security</Button>} />
      <PagePanel>
        <Show when={member}>
          {member && <MemberProfileView member={member} members={memberProfile.data?.members ?? []} signInEmail={data.email} pageTitle={PAGE_TITLE} />}
        </Show>
        <Show when={!member}>
          <SecondaryCard title="Account Information">
            <Stack gap={4}>
              <Row gap={4} wrap>
                <Avatar name={name || 'User'} src={photoUrl} size="lg" />
                <Stack gap={1}>
                  <Text id="txtProfileName" size="md" weight="semibold">{name}</Text>
                  <Text id="txtProfileEmail" tone="muted">{data.email}</Text>
                  <Text id="txtProfileRole" tone="muted">{data.roleName}</Text>
                  <Show when={data.parishName}>
                    <Text id="txtProfileParish" tone="muted">{data.parishName}</Text>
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
                <Text id="txtProfileMobile" tone="muted">{data.mobile ?? '-'}</Text>
              </Stack>
              <Stack gap={1}>
                <Text weight="semibold">Mailing Address</Text>
                <Text id="txtProfileMailingAddress" tone="muted">{addressLine([data.mailingAddressLine1, data.mailingAddressLine2, data.mailingCity, data.mailingStateName, data.mailingZipCode, data.mailingCountryName])}</Text>
              </Stack>
              <Stack gap={1}>
                <Text weight="semibold">Physical Address</Text>
                <Text id="txtProfilePhysicalAddress" tone="muted">{data.isPhysicalSameAsMailing ? 'Same As Mailing Address' : addressLine([data.physicalAddressLine1, data.physicalAddressLine2, data.physicalCity, data.physicalStateName, data.physicalZipCode, data.physicalCountryName])}</Text>
              </Stack>
            </Grid>
          </SecondaryCard>
        </Show>
        <Show when={!isMember}>
          <SignatureCard pageTitle={PAGE_TITLE} />
        </Show>
        <Show when={!member}>
          <ContactDetailsModal profile={data} open={editing} pageTitle={PAGE_TITLE} onClose={() => { setEditing(false) }} />
        </Show>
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
      </PagePanel>
    </Stack>
  )
  //#endregion
}
