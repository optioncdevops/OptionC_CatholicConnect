import { useEffect, useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { Save, UserRound, X } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormTextField } from '@app/components/formControls'
import { Fact, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useMyProfile, useSaveMyProfile } from '../hooks/useMyProfile'
import type { MyProfileValues } from '../types/MyProfile.types'
import { toMyProfileValues } from '../utils/myProfileUtils'
import { MY_PROFILE_FIELD_LIMITS, myProfileSchema } from '../validators/MyProfile.validator'
import { ChangePasswordForm } from './partials/ChangePasswordForm'

const PAGE_TITLE = 'My Profile'

/** The signed-in person's own name and phone (the e-mail and role are read only), and Change Password. */
export default function MyProfilePage() {
  //#region Hooks
  const { data, isLoading, error } = useMyProfile()
  const save = useSaveMyProfile()
  //#endregion

  //#region States
  const [saveError, setSaveError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, reset, formState: { isDirty } } = useForm<MyProfileValues>({ resolver: zodResolver(myProfileSchema), mode: 'onBlur', defaultValues: toMyProfileValues(undefined) })
  //#endregion

  //#region Effects
  useEffect(() => { reset(toMyProfileValues(data)) }, [data, reset])
  //#endregion

  //#region Handlers
  const submit = handleSubmit((values) => {
    setSaveError(undefined)
    save.mutate(values, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result) },
      onError: (e) => { setSaveError(errorMessage(e)) },
    })
  }, (errors) => { notify.error(PAGE_TITLE, collectFieldErrorMessages(errors)) })
  //#endregion

  //#region Render
  if (isLoading) return <PageSpinner />
  return (
    <Stack gap={5}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} breadcrumbs={[{ label: 'Home', to: '/' }, { label: PAGE_TITLE }]} />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <FormRequiredNote id="txtRequiredNote" />
      <Form id="formMyProfile" onSubmit={(e) => { void submit(e) }} error={saveError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={save.isPending}>
        <FormSection id="sectionMyDetails" title="My Details" icon={<Icon as={UserRound} />}>
          <FormGrid cols={3}>
            <Fact id="txtTitle" label="Title" value={data?.title} />
            <Fact id="txtEmail" label="Email" value={data?.email} />
            <Fact id="txtRole" label="Role" value={data?.role} />
            <FormTextField control={control} id="txtFirstName" name="firstName" label="First Name" placeholder="Enter first name" maxLength={MY_PROFILE_FIELD_LIMITS.name} autoFocus required />
            <FormTextField control={control} id="txtLastName" name="lastName" label="Last Name" placeholder="Enter last name" maxLength={MY_PROFILE_FIELD_LIMITS.name} required />
            <FormTextField control={control} id="txtPhone" name="phone" label="Phone" type="tel" inputFormat="phone" placeholder="Enter phone" />
          </FormGrid>
        </FormSection>
        <FormActions variant="inline">
          <Button id="btnSaveProfile" type="submit" startIcon={<Icon as={Save} />} loading={save.isPending}>Save</Button>
          <Button id="btnCancelProfile" variant="outline" startIcon={<Icon as={X} />} onClick={() => { reset(toMyProfileValues(data)) }}>Cancel</Button>
        </FormActions>
      </Form>
      <ChangePasswordForm />
    </Stack>
  )
  //#endregion
}
