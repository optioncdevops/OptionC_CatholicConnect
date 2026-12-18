import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Save } from '@app/components/icons/fontAwesome'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions } from '@app/components/formControls'
import { Fact, Grid, Show, Stack } from '@app/components/layout'
import { Button, Icon, SecondaryCard } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { formatPhoneDisplay } from '@app/utilities/inputFormat'
import { joinFilled } from '@app/utilities/valueConvert'
import { useUpdateCongregationMember } from '../../hooks/useCongregationDetails'
import type { CongregationMemberFormValues, CongregationMemberTabProps } from '../../types/Congregation.types'
import { EMPTY_MEMBER, MEMBER_KIND_OPTIONS, statusText, toMemberFields, toMemberFormValues } from '../../utils/congregationUtils'
import { congregationMemberSchema } from '../../validators/Congregation.validator'
import { MemberFields } from './MemberFields'

const PAGE_TITLE = 'Member Details'

/**
 * The Details tab of the Member Details page: the person (read only; it is edited on the Religious Men / Women / Seminarians or Pastors page) and the member fields (entry and
 * profession dates, status, notes), saved with the API message in the toast.
 */
export function MemberDetailsTab({ kind, member, canWrite }: CongregationMemberTabProps) {
  //#region Hooks
  const save = useUpdateCongregationMember(kind, member.id)
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<CongregationMemberFormValues>({
    mode: 'onChange',
    resolver: zodResolver(congregationMemberSchema),
    defaultValues: EMPTY_MEMBER,
    values: toMemberFormValues(member),
  })
  //#endregion

  //#region Handlers
  const handleValid = async (values: CongregationMemberFormValues) => {
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, await save.mutateAsync(toMemberFields(values)))
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<CongregationMemberFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(handleValid, handleInvalid)
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <SecondaryCard id="cardMemberPerson" title="Person">
        <Grid cols={3}>
          <Fact id="txtMemberName" label="Name" value={joinFilled([member.prefixName, member.firstName, member.lastName], ' ')} />
          <Fact id="txtMemberKind" label="Kind" value={statusText(MEMBER_KIND_OPTIONS, member.memberKind)} />
          <Fact id="txtMemberDateOfBirth" label="Date Of Birth" value={formatDate(member.dateOfBirth)} />
          <Fact id="txtMemberEmail" label="Email" value={member.email} />
          <Fact id="txtMemberMobile" label="Mobile Number" value={formatPhoneDisplay(member.mobile)} />
          <Fact id="txtMemberParish" label="Parish" value={member.parishName} />
        </Grid>
      </SecondaryCard>
      <Form id={`form${kind.label}Member`} onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={PAGE_TITLE}>
        <MemberFields control={control} />
        <Show when={canWrite}>
          <FormActions>
            <Button startIcon={<Icon as={Save} />} id={`btnSave${kind.label}Member`} type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </FormActions>
        </Show>
      </Form>
    </Stack>
  )
  //#endregion
}
