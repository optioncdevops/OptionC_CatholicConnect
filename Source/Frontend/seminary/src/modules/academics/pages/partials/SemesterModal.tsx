import { useEffect } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { Save, X } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { Form, FormGrid, FormRequiredNote, FormSelect, FormTextField } from '@app/components/formControls'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useSetUpSemester } from '../../hooks/useAcademics'
import type { SemesterValues } from '../../types/Academics.types'
import { EMPTY_SEMESTER_VALUES, TERM_OPTIONS, toSemesterInput } from '../../utils/academicsUtils'
import { ACADEMICS_FIELD_LIMITS, semesterSchema } from '../../validators/Academics.validator'

const TITLE = 'Set Up Semester'

/** Set Up Semester (Administration group): the academic year, the term and its dates; the new semester opens for courses and enrollments. */
export function SemesterModal({ open, onClose, onCreated }: { open: boolean; onClose: () => void; onCreated: (semesterId: number) => void }) {
  //#region Hooks
  const setUp = useSetUpSemester()
  //#endregion

  //#region Form
  const { control, handleSubmit, reset } = useForm<SemesterValues>({ resolver: zodResolver(semesterSchema), mode: 'onBlur', defaultValues: EMPTY_SEMESTER_VALUES })
  //#endregion

  //#region Effects
  useEffect(() => { if (open) reset(EMPTY_SEMESTER_VALUES) }, [open, reset])
  //#endregion

  //#region Handlers
  const submit = handleSubmit((values) => {
    setUp.mutate(toSemesterInput(values), {
      onSuccess: (result) => { notify.result(TITLE, result); onCreated(result.data); onClose() },
      onError: (e) => { notify.failure(TITLE, e) },
    })
  }, (errors) => { notify.error(TITLE, collectFieldErrorMessages(errors)) })
  //#endregion

  //#region Render
  return (
    <Modal
      id="dlgSetUpSemester"
      open={open}
      onClose={onClose}
      title={TITLE}
      footer={(
        <>
          <Button id="btnSaveSemester" type="submit" form="formSemester" startIcon={<Icon as={Save} />} loading={setUp.isPending}>Save</Button>
          <Button id="btnCancelSemester" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Cancel</Button>
        </>
      )}
    >
      <Form id="formSemester" onSubmit={(e) => { void submit(e) }}>
        <FormRequiredNote placement="inline" />
        <FormGrid cols={2}>
          <FormTextField control={control} id="txtSemesterYear" name="year" label="Academic Year" placeholder="Enter academic year" maxLength={ACADEMICS_FIELD_LIMITS.year} autoFocus required />
          <FormSelect control={control} id="ddlSemesterTerm" name="term" label="Term" placeholder="Select term" options={TERM_OPTIONS} searchable={false} required />
          <FormTextField control={control} id="dtpSemesterStart" name="start" label="Start Date" type="date" placeholder="Select start date" required />
          <FormTextField control={control} id="dtpSemesterEnd" name="end" label="End Date" type="date" placeholder="Select end date" required />
        </FormGrid>
      </Form>
    </Modal>
  )
  //#endregion
}
