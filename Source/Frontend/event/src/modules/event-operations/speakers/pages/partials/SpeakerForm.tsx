import { useEffect, useMemo, useState } from 'react'
import { Save, Trash2, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { FileUpload, Form, FormActions, FormGrid, FormRadioGroup, FormRequiredNote, FormSection, FormSelect, FormSpan, FormTextField, FormTextarea } from '@app/components/form'
import { Show, Stack, Text } from '@app/components/layout'
import { Avatar, Button, ConfirmDialog, Icon, IconButton } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useUnsavedChangesGuard } from '@modules/event-context'
import { SpeakerLogoTile } from '../../components/SpeakerLogo'
import { useCreateSpeaker, useDeleteSpeakerLogo, useExistingUsers, useUpdateSpeaker, useUploadSpeakerLogo } from '../../hooks/useSpeakers'
import type { Speaker, SpeakerFormState, SpeakerFormValues } from '../../types/Speaker.types'
import { SPEAKER_KINDS, emptySpeaker, speakerListPath, toExistingUserOptions, toExistingUserQuery, toFormValues, toInput } from '../../utils/speakerUtils'
import { SPEAKER_FIELD_LIMITS, SPEAKER_FILE_LIMITS, speakerSchema, validateSpeakerLogo } from '../../validators/Speaker.validator'

export interface SpeakerFormProps {
  eventId: number
  /** The speaker to edit; undefined for an add. */
  speaker?: Speaker
  /** False for a Read Only role, a Completed event or a switched-off module: every field is read only, no Save and no logo change. */
  canChange: boolean
  /** The title of the page: the title of every toast and of the error alert (rule F-11). */
  pageTitle: string
}

/**
 * The speaker form, one for an add and an edit: the Speaker Source dropdown, "New Speaker" (typed names and e-mail) or "Existing User" (the Existing User dropdown
 * next to it: a user of the parish, searched on the server; a user who is already a speaker of the event cannot be chosen; the name and the e-mail of the chosen user load
 * below it), the job title and organization, then the profile and the photo (PNG, JPEG or GIF, at most 1 MB) in one row. The speaker is saved first and the chosen logo uploaded with its id; a saved speaker returns to the list. The API checks every rule again.
 */
export function SpeakerForm({ eventId, speaker, canChange, pageTitle }: SpeakerFormProps) {
  //#region Hooks
  const navigate = useNavigate()
  const create = useCreateSpeaker()
  const update = useUpdateSpeaker()
  const uploadLogo = useUploadSpeakerLogo()
  const removeLogo = useDeleteSpeakerLogo()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [userText, setUserText] = useState('')
  const [files, setFiles] = useState<File[]>([])
  const [confirmRemoveLogo, setConfirmRemoveLogo] = useState(false)
  //#endregion

  //#region Form
  const { control, handleSubmit, setValue, formState: { isSubmitting, isDirty } } = useForm<SpeakerFormValues>({
    resolver: zodResolver(speakerSchema),
    defaultValues: speaker ? toFormValues(speaker) : emptySpeaker(),
  })
  const kind = useWatch({ control, name: 'kind' })
  //#endregion

  //#region Functions
  const isExisting = kind === 'existing'
  const userSearch = useDebounce(userText, appConfig.searchDebounceMs)
  const users = useExistingUsers(toExistingUserQuery(eventId, userSearch), isExisting && canChange)
  const userOptions = useMemo(() => toExistingUserOptions(users.data, speaker), [users.data, speaker])
  const kindOptions = useMemo(() => SPEAKER_KINDS.map((option) => ({ value: option.value, label: option.label, disabled: !canChange })), [canChange])
  const userId = useWatch({ control, name: 'userId' })
  const chosenUser = users.data?.find((item) => String(item.id) === userId)
  // The API sends the name of a picker user as one text: the first word is the first name and the rest the last name (a preview: the API copies the real names when it saves).
  const [pickedFirstName = '', ...pickedLastNameWords] = (chosenUser?.name ?? '').split(' ')
  const pickedLastName = pickedLastNameWords.join(' ')
  const pickedEmail = chosenUser?.email
  const chosenPhotoUrl = useObjectUrl(files[0])
  const goToList = () => { void navigate(speakerListPath(eventId)) }
  const guard = useUnsavedChangesGuard(isDirty, goToList)
  //#endregion

  //#region Effects
  // A chosen user fills the first name, the last name and the e-mail of the form (they stay the same fields as for a new speaker).
  useEffect(() => {
    if (kind !== 'existing' || pickedEmail === undefined) return
    setValue('firstName', pickedFirstName)
    setValue('lastName', pickedLastName)
    setValue('email', pickedEmail)
  }, [kind, pickedEmail, pickedFirstName, pickedLastName, setValue])
  //#endregion

  //#region Handlers
  const onValid = async (values: SpeakerFormValues) => {
    setFormError(undefined)
    const file = files[0]
    const fileProblem = file ? validateSpeakerLogo(file) : undefined
    if (fileProblem) {
      notify.warning(pageTitle, fileProblem)
      return
    }
    let id = speaker?.id
    try {
      if (speaker) {
        notify.result(pageTitle, await update.mutateAsync({ eventId, id: speaker.id, input: toInput(values) }))
      } else {
        const result = await create.mutateAsync({ eventId, input: toInput(values) })
        notify.result(pageTitle, result)
        id = result.data
      }
    } catch (e) {
      setFormError(errorMessage(e))
      return
    }
    if (file && id !== undefined) {
      try {
        notify.result(pageTitle, await uploadLogo.mutateAsync({ eventId, id, file }))
      } catch (e) {
        notify.failure(pageTitle, e)
        const editState: SpeakerFormState = { eventId, id }
        if (!speaker) void navigate('/edit-speaker', { replace: true, state: editState })
        return
      }
    }
    goToList()
  }

  const onInvalid = (errors: FieldErrors<SpeakerFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }

  const confirmLogoRemoval = () => {
    if (!speaker) return
    removeLogo.mutate({ eventId, id: speaker.id }, {
      onSuccess: (result) => { notify.result(pageTitle, result); setConfirmRemoveLogo(false) },
      onError: (e) => { notify.failure(pageTitle, e); setConfirmRemoveLogo(false) },
    })
  }
  //#endregion

  //#region Render
  return (
    <Form id="formSpeaker" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormRequiredNote id="txtSpeakerRequiredNote" />
      <FormSection id="sectionSpeaker" title="Speaker">
        <FormGrid>
          <FormSpan>
            <FormGrid>
              <FormRadioGroup control={control} id="rdoSpeakerKind" name="kind" legend="Speaker Type" inline options={kindOptions} />
              <Show when={isExisting}>
                <FormSelect
                  control={control}
                  id="ddlSpeakerUser"
                  name="userId"
                  label="Existing User"
                  required
                  clearable={false}
                  placeholder="Select existing user"
                  options={userOptions}
                  onSearch={setUserText}
                  loading={users.isFetching}
                  disabled={!canChange}
                />
              </Show>
            </FormGrid>
          </FormSpan>
          <FormTextField control={control} id="txtSpeakerFirstName" name="firstName" label="First Name" required autoFocus placeholder="Enter first name" maxLength={SPEAKER_FIELD_LIMITS.firstName} disabled={!canChange} readOnly={isExisting} autoComplete="off" />
          <FormTextField control={control} id="txtSpeakerLastName" name="lastName" label="Last Name" required placeholder="Enter last name" maxLength={SPEAKER_FIELD_LIMITS.lastName} disabled={!canChange} readOnly={isExisting} autoComplete="off" />
          <FormTextField control={control} id="txtSpeakerEmail" name="email" label="Email" type="email" required placeholder="Enter email" maxLength={SPEAKER_FIELD_LIMITS.email} disabled={!canChange} readOnly={isExisting} autoComplete="off" />
          <FormTextField control={control} id="txtSpeakerJobTitle" name="jobTitle" label="Job Title" placeholder="Enter job title" maxLength={SPEAKER_FIELD_LIMITS.jobTitle} disabled={!canChange} />
          <FormTextField control={control} id="txtSpeakerOrganization" name="organization" label="Organization" placeholder="Enter organization" maxLength={SPEAKER_FIELD_LIMITS.organization} disabled={!canChange} />
          <FormSpan>
            <FormGrid cols={2}>
              <FormTextarea control={control} id="txtaSpeakerProfile" name="profile" label="Profile" placeholder="Enter profile" rows={2} maxLength={SPEAKER_FIELD_LIMITS.profile} showCount disabled={!canChange} />
              <Stack gap={2}>
                {speaker?.logoFileName ? (
                  <SpeakerLogoTile
                    eventId={eventId}
                    speaker={speaker}
                    actions={canChange && speaker.logoFileName ? <IconButton id="btnRemoveSpeakerLogo" label="Remove Photo" tone="danger" size="sm" icon={<Icon as={Trash2} />} onClick={() => { setConfirmRemoveLogo(true) }} /> : undefined}
                  />
                ) : null}
                <Show when={!canChange && !speaker?.logoFileName}>
                  <Text id="txtNoSpeakerPhoto" tone="muted">No Photo Yet.</Text>
                </Show>
                <Show when={canChange}>
                  <FileUpload
                    id="fileSpeakerLogo"
                    label={speaker?.logoFileName ? 'Replace Photo' : 'Upload Photo'}
                    value={files}
                    onChange={setFiles}
                    preview={chosenPhotoUrl ? <Avatar name="Chosen Photo" src={chosenPhotoUrl} size="lg" /> : undefined}
                    extensions={SPEAKER_FILE_LIMITS.extensions}
                    maxSizeMb={SPEAKER_FILE_LIMITS.logoMaxSizeMb}
                    onReject={(message) => { notify.warning(pageTitle, message) }}
                  />
                </Show>
              </Stack>
            </FormGrid>
          </FormSpan>
        </FormGrid>
      </FormSection>

      <FormActions>
        <Show when={canChange}>
          <Button startIcon={<Icon as={Save} />} id="btnSaveSpeaker" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        </Show>
        <Button startIcon={<Icon as={X} />} id="btnCancelSpeaker" variant="outline" onClick={guard.requestLeave} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
      <ConfirmDialog id="dlgDiscardSpeaker" {...guard.dialogProps} />
      <ConfirmDialog
        id="dlgRemoveSpeakerLogo"
        open={confirmRemoveLogo}
        title="Remove Photo"
        message="Are you sure to remove the Photo of this speaker? This cannot be undone."
        confirmLabel="Remove"
        tone="danger"
        loading={removeLogo.isPending}
        onConfirm={confirmLogoRemoval}
        onCancel={() => { setConfirmRemoveLogo(false) }}
      />
    </Form>
  )
  //#endregion
}
