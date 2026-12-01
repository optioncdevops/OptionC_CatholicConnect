import { useEffect } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { Save, X } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { Form, FormGrid, FormMultiSelect, FormRequiredNote, FormSelect, FormSpan, FormTextField } from '@app/components/formControls'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { useSaveCourse } from '../../hooks/useAcademics'
import type { AcademicsLookups, CourseRow, CourseValues } from '../../types/Academics.types'
import { toCourseInput, toCourseValues } from '../../utils/academicsUtils'
import { ACADEMICS_FIELD_LIMITS, courseSchema } from '../../validators/Academics.validator'

export interface CourseModalProps {
  open: boolean
  /** The course to edit, or null to add one. */
  course: CourseRow | null
  semesterId: number
  lookups: AcademicsLookups | undefined
  onClose: () => void
}

/** Add Course / Edit Course: code, title, area (Settings), credit hours, the Faculty member who teaches it and the year levels it is meant for. */
export function CourseModal({ open, course, semesterId, lookups, onClose }: CourseModalProps) {
  //#region Hooks
  const save = useSaveCourse()
  //#endregion

  //#region Form
  const title = course ? 'Edit Course' : 'Add Course'
  const { control, handleSubmit, reset } = useForm<CourseValues>({ resolver: zodResolver(courseSchema), mode: 'onBlur', defaultValues: toCourseValues(null) })
  //#endregion

  //#region Effects
  useEffect(() => { if (open) reset(toCourseValues(course)) }, [open, course, reset])
  //#endregion

  //#region Handlers
  const submit = handleSubmit((values) => {
    save.mutate({ id: course?.id ?? null, input: toCourseInput(values, semesterId, toPositiveInt) }, {
      onSuccess: (result) => { notify.result('Courses And Grades', result); onClose() },
      onError: (e) => { notify.failure('Courses And Grades', e) },
    })
  }, (errors) => { notify.error(title, collectFieldErrorMessages(errors)) })
  //#endregion

  //#region Render
  return (
    <Modal
      id="dlgCourse"
      open={open}
      onClose={onClose}
      title={title}
      size="lg"
      footer={(
        <>
          <Button id="btnSaveCourse" type="submit" form="formCourse" startIcon={<Icon as={Save} />} loading={save.isPending}>Save</Button>
          <Button id="btnCancelCourse" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Cancel</Button>
        </>
      )}
    >
      <Form id="formCourse" onSubmit={(e) => { void submit(e) }}>
        <FormRequiredNote placement="inline" />
        <FormGrid cols={2}>
          <FormTextField control={control} id="txtCourseCode" name="code" label="Course Code" placeholder="Enter course code" maxLength={ACADEMICS_FIELD_LIMITS.code} hint="Letters, a space and three digits: PHIL 301." autoFocus required />
          <FormTextField control={control} id="txtCourseTitle" name="title" label="Course Title" placeholder="Enter course title" maxLength={ACADEMICS_FIELD_LIMITS.title} required />
          <FormSelect control={control} id="ddlCourseArea" name="area" label="Area" placeholder="Select area" options={lookups?.areas ?? []} searchable={false} required />
          <FormTextField control={control} id="txtCourseCredits" name="credits" label="Credit Hours" type="number" placeholder="Enter credit hours" min={ACADEMICS_FIELD_LIMITS.creditsMin} max={ACADEMICS_FIELD_LIMITS.creditsMax} required />
          <FormSelect control={control} id="ddlCourseFaculty" name="facultyId" label="Faculty" placeholder="Select faculty" options={lookups?.faculty ?? []} required />
          <FormSpan>
            <FormMultiSelect control={control} id="ddlCourseYearLevels" name="yearLevels" label="Year Levels" placeholder="Select year levels" options={lookups?.yearLevels ?? []} required />
          </FormSpan>
        </FormGrid>
      </Form>
    </Modal>
  )
  //#endregion
}
