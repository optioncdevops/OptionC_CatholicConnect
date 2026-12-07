import { useEffect, useMemo } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { Save, X } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { Form, FormGrid, FormRequiredNote, FormSelect, FormTextField } from '@app/components/formControls'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useAddSemester } from '../../hooks/useAcademics'
import type { AcademicsLookups, SemesterValues } from '../../types/Academics.types'
import { EMPTY_SEMESTER_VALUES, TERM_OPTIONS, toSemesterInput } from '../../utils/academicsUtils'
import { semesterSchema } from '../../validators/Academics.validator'

const TITLE = 'Set Up Semester'

export interface SemesterModalProps {
  open: boolean
  lookups: AcademicsLookups | undefined
  onClose: () => void
  onCreated: (semesterId: number) => void
}

/** Set Up Semester (Administration group): the academic year (Settings), the term and its dates; the new semester opens for courses and enrollments. */
export function SemesterModal({ open, lookups, onClose, onCreated }: SemesterModalProps) {
  //#region Hooks
  const setUp = useAddSemester()
  //#endregion

  //#region Form
  const { control, handleSubmit, reset } = useForm<SemesterValues>({ resolver: zodResolver(semesterSchema), mode: 'onBlur', defaultValues: EMPTY_SEMESTER_VALUES })
  const years = useMemo(() => lookups?.academicYears ?? [], [lookups])
  const yearOptions = years.map((year) => ({ value: String(year.id), label: year.name }))
  //#endregion

  //#region Effects
  useEffect(() => {
    if (open) reset({ ...EMPTY_SEMESTER_VALUES, academicYearId: String(years.find((year) => year.isCurrent)?.id ?? '') })
  }, [open, reset, years])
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
      footerAlign="center"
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
          <FormSelect control={control} id="ddlSemesterYear" name="academicYearId" label="Academic Year" placeholder="Select academic year" options={yearOptions} searchable={false} clearable={false} required />
          <FormSelect control={control} id="ddlSemesterTerm" name="term" label="Term" placeholder="Select term" options={TERM_OPTIONS} searchable={false} clearable={false} required />
          <FormTextField control={control} id="dtpSemesterStart" name="start" label="Start Date" type="date" placeholder="Select start date" clearable={false} />
          <FormTextField control={control} id="dtpSemesterEnd" name="end" label="End Date" type="date" placeholder="Select end date" clearable={false} />
        </FormGrid>
      </Form>
    </Modal>
  )
  //#endregion
}
