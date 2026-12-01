import { useEffect, useMemo, useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import type { ColumnDef } from '@tanstack/react-table'
import { BookMarked, Plus, Send, X } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Form, FormGrid, FormRequiredNote, FormTextField, FormTextarea } from '@app/components/formControls'
import { Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, Icon, Modal, PrimaryCard } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useSubmitPetition } from '../../hooks/useMyPortal'
import type { MyFormation, MyPetition, PetitionValues } from '../../types/MyPortal.types'
import { MY_PORTAL_TODAY, PETITION_TONE } from '../../utils/myPortalUtils'
import { MY_PORTAL_FIELD_LIMITS, petitionSchema } from '../../validators/MyPortal.validator'

const TITLE = 'Petitions'

/** His milestone petitions with their status; New Petition is offered only for the next milestone he is eligible for. */
export function PetitionsCard({ formation }: { formation: MyFormation }) {
  //#region Hooks
  const submitPetition = useSubmitPetition()
  //#endregion

  //#region States
  const [open, setOpen] = useState(false)
  const [error, setError] = useState<string>()
  //#endregion

  //#region Form
  const schema = useMemo(() => petitionSchema(MY_PORTAL_TODAY), [])
  const { control, handleSubmit, reset } = useForm<PetitionValues>({ resolver: zodResolver(schema), mode: 'onBlur', defaultValues: { plannedDate: '', letter: '' } })
  const milestone = formation.eligible.milestone
  //#endregion

  //#region Effects
  useEffect(() => {
    if (open) {
      reset({ plannedDate: '', letter: '' })
      setError(undefined)
    }
  }, [open, reset])
  //#endregion

  //#region Handlers
  const submit = handleSubmit((values) => {
    submitPetition.mutate({ plannedDate: values.plannedDate, letter: values.letter.trim() }, {
      onSuccess: (result) => { notify.result(TITLE, result); setOpen(false) },
      onError: (e) => { setError(errorMessage(e)) },
    })
  }, (errors) => { notify.error('New Petition', collectFieldErrorMessages(errors)) })
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<MyPetition>[]>(() => [
    { id: 'milestone', header: 'Milestone', accessorKey: 'milestone' },
    { id: 'petitionDate', header: 'Petition Date', accessorKey: 'petitionDate', cell: ({ row }) => formatDate(row.original.petitionDate) },
    { id: 'plannedDate', header: 'Planned Date', accessorKey: 'plannedDate', cell: ({ row }) => formatDate(row.original.plannedDate) },
    { id: 'status', header: 'Status', accessorKey: 'status', cell: ({ row }) => <Badge tone={PETITION_TONE[row.original.status]} dot>{row.original.status}</Badge> },
  ], [])
  //#endregion

  //#region Render
  return (
    <PrimaryCard
      id="cardMyPetitions"
      title={TITLE}
      actions={milestone ? <Button id="btnNewPetition" size="sm" startIcon={<Icon as={Plus} />} onClick={() => { setOpen(true) }}>New Petition</Button> : <Icon as={BookMarked} />}
    >
      <Stack gap={3}>
        <Show when={!milestone}>
          <Alert tone="info" title="No New Petition Now">{formation.eligible.reason}</Alert>
        </Show>
        <DataTable id="tblMyPetitions" columns={columns} data={formation.petitions} getRowId={(petition) => String(petition.id)} searchable={false} columnMenu={false} hidePrint level="secondary" emptyTitle="No Petitions Yet" />
      </Stack>
      <Modal
        id="dlgNewPetition"
        open={open}
        onClose={() => { setOpen(false) }}
        title={`New Petition · ${milestone ?? ''}`}
        description="The formation team votes on it and the Admin sends it to your sponsor."
        size="lg"
        footer={(
          <>
            <Button id="btnSubmitPetition" type="submit" form="formPetition" startIcon={<Icon as={Send} />} loading={submitPetition.isPending}>Submit</Button>
            <Button id="btnCancelPetition" variant="outline" startIcon={<Icon as={X} />} onClick={() => { setOpen(false) }}>Cancel</Button>
          </>
        )}
      >
        <Form id="formPetition" onSubmit={(e) => { void submit(e) }} error={error} errorTitle={TITLE}>
          <FormRequiredNote placement="inline" />
          <FormGrid cols={1}>
            <FormTextField control={control} id="dtpPlannedDate" name="plannedDate" label="Planned Date" type="date" placeholder="Select planned date" min={MY_PORTAL_TODAY} hint="The date of the ceremony you are asking for." autoFocus required />
            <FormTextarea control={control} id="txtaPetitionLetter" name="letter" label="Petition Letter" placeholder="Enter petition letter" rows={8} maxLength={MY_PORTAL_FIELD_LIMITS.letter} showCount required />
          </FormGrid>
        </Form>
      </Modal>
    </PrimaryCard>
  )
  //#endregion
}
