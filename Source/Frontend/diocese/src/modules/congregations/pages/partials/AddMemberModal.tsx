import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Save, X } from '@app/components/icons/fontAwesome'
import { useForm, type FieldErrors } from 'react-hook-form'
import { FormSelect } from '@app/components/formControls'
import { notify } from '@app/components/feedback'
import { Row, Stack, Text } from '@app/components/layout'
import { Button, Icon, Modal, TextLink } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useAddCongregationMember, useCongregationPersonOptions } from '../../hooks/useCongregationDetails'
import type { CongregationMemberAddFormValues } from '../../types/Congregation.types'
import { EMPTY_MEMBER_ADD, toMemberFields, toPersonIds, toPersonOptions, type CongregationKindConfig } from '../../utils/congregationUtils'
import { congregationMemberAddSchema } from '../../validators/Congregation.validator'
import { MemberFields } from './MemberFields'

export interface AddMemberModalProps {
  kind: CongregationKindConfig
  presenceId: number
  onClose: () => void
}

/**
 * The Add Member dialog: an existing person (searched on the server among the persons of the diocese of the menu's type who are not yet members: Men the religious men,
 * seminarians and pastors, Women the religious women), with a hint to add a new person first on the person pages, and the member fields. It closes after a successful save
 * and stays open on a refusal.
 */
export function AddMemberModal({ kind, presenceId, onClose }: AddMemberModalProps) {
  //#region States
  const [search, setSearch] = useState('')
  //#endregion

  //#region Hooks
  const debouncedSearch = useDebounce(search, appConfig.searchDebounceMs)
  const save = useAddCongregationMember(kind, presenceId)
  const persons = useCongregationPersonOptions(kind, debouncedSearch)
  //#endregion

  //#region Form
  const { control, handleSubmit } = useForm<CongregationMemberAddFormValues>({ resolver: zodResolver(congregationMemberAddSchema), defaultValues: EMPTY_MEMBER_ADD })
  //#endregion

  //#region Handlers
  const onValid = (values: CongregationMemberAddFormValues) => {
    save.mutate({ person: toPersonIds(values.person), fields: toMemberFields(values) }, {
      onSuccess: (result) => { notify.result(kind.title, result); onClose() },
      onError: (e) => { notify.failure(kind.title, e) },
    })
  }

  const onInvalid = (errors: FieldErrors<CongregationMemberAddFormValues>) => {
    notify.error(kind.title, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(onValid, onInvalid)
  //#endregion

  //#region Render
  return (
    <Modal
      id={`dlgAdd${kind.label}Member`}
      open
      onClose={onClose}
      title="Add Member"
      footer={(
        <>
          <Button id={`btnSave${kind.label}Member`} variant="primary" startIcon={<Icon as={Save} />} loading={save.isPending} onClick={() => { void submit() }}>Save</Button>
          <Button id={`btnCancel${kind.label}Member`} variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Cancel</Button>
        </>
      )}
    >
      <Stack gap={3}>
        <FormSelect id="ddlMemberPerson" control={control} name="person" label="Person" required placeholder="Search by first or last name" options={toPersonOptions(persons.data ?? [])} onSearch={setSearch} loading={persons.isFetching} />
        <Row gap={2} wrap>
          <Text id="txtMemberPersonHint" tone="muted">Not In The List? Add The Person First On</Text>
          {kind.personPages.map((page) => (
            <TextLink key={page.path} id={`lnkMemberPersonPage${page.label.replace(/\s/g, '')}`} to={page.path}>{page.label}</TextLink>
          ))}
        </Row>
        <MemberFields control={control} />
      </Stack>
    </Modal>
  )
  //#endregion
}
