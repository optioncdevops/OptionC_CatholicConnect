import { useEffect, useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch } from 'react-hook-form'
import { UserMinus, UserPlus, X } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { Form, FormGrid, FormMultiSelect, FormRadioGroup, FormSelect, FormSpan } from '@app/components/formControls'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Button, ConfirmDialog, EmptyState, Icon, IconButton, Modal, SecondaryCard } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { useCourse, useEnroll, useRemoveEnrollment } from '../../hooks/useAcademics'
import type { AcademicsLookups, CourseRow, EnrollValues, GradeRow } from '../../types/Academics.types'
import { ENROLL_MODE_OPTIONS, gradeText } from '../../utils/academicsUtils'
import { enrollSchema } from '../../validators/Academics.validator'

const TITLE = 'Enroll Seminarians'

const EMPTY: EnrollValues = { mode: 'yearLevel', yearLevelId: '', seminarianIds: [] }

export interface EnrollModalProps {
  course: CourseRow | null
  lookups: AcademicsLookups | undefined
  onClose: () => void
}

/** Enroll Seminarians (Administration group): a whole year level or men picked one by one; the enrolled list below, each with Remove. */
export function EnrollModal({ course, lookups, onClose }: EnrollModalProps) {
  //#region Hooks
  const { data: detail } = useCourse(course?.id)
  const enroll = useEnroll()
  const unenroll = useRemoveEnrollment()
  //#endregion

  //#region States
  const [toRemove, setToRemove] = useState<GradeRow | null>(null)
  //#endregion

  //#region Form
  const { control, handleSubmit, reset } = useForm<EnrollValues>({ resolver: zodResolver(enrollSchema), mode: 'onBlur', defaultValues: EMPTY })
  const mode = useWatch({ control, name: 'mode' })
  const enrolled = detail?.enrollments ?? []
  const enrolledIds = new Set(enrolled.map((row) => row.seminarianId))
  const yearLevels = lookups?.yearLevels ?? []
  const yearLevelOptions = yearLevels.map((level) => ({ value: String(level.id), label: level.name }))
  const candidates = (lookups?.seminarians ?? []).filter((person) => !enrolledIds.has(person.id))
    .map((person) => ({ value: String(person.id), label: person.name, description: yearLevels.find((level) => level.id === person.yearLevelId)?.name }))
  //#endregion

  //#region Effects
  useEffect(() => { if (course) reset(EMPTY) }, [course, reset])
  //#endregion

  //#region Handlers
  const submit = handleSubmit((values) => {
    if (!course) return
    const byYearLevel = values.mode === 'yearLevel'
    const seminarianIds = byYearLevel ? [] : values.seminarianIds.map(toPositiveInt).filter((id): id is number => id !== undefined)
    enroll.mutate({ courseId: course.id, yearLevelId: byYearLevel ? toPositiveInt(values.yearLevelId) ?? null : null, seminarianIds }, {
      onSuccess: (result) => { notify.result(TITLE, result); reset({ ...values, seminarianIds: [] }) },
      onError: (e) => { notify.failure(TITLE, e) },
    })
  }, (errors) => { notify.error(TITLE, collectFieldErrorMessages(errors)) })

  const handleRemove = () => {
    if (!course || !toRemove) return
    unenroll.mutate({ courseId: course.id, seminarianId: toRemove.seminarianId }, {
      onSuccess: (result) => { notify.result(TITLE, result); setToRemove(null) },
      onError: (e) => { notify.failure(TITLE, e); setToRemove(null) },
    })
  }
  //#endregion

  //#region Render
  return (
    <Modal
      id="dlgEnroll"
      open={course !== null}
      onClose={onClose}
      title={`${TITLE} · ${course?.courseCode ?? ''}`}
      description={course?.title}
      placement="right"
      size="lg"
      footer={(
        <>
          <Button id="btnEnroll" type="submit" form="formEnroll" startIcon={<Icon as={UserPlus} />} loading={enroll.isPending}>Enroll</Button>
          <Button id="btnCancelEnroll" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Cancel</Button>
        </>
      )}
    >
      <Stack gap={4}>
        <Form id="formEnroll" onSubmit={(e) => { void submit(e) }}>
          <FormGrid cols={1}>
            <FormRadioGroup control={control} id="rdoEnrollMode" name="mode" legend="Enroll" options={ENROLL_MODE_OPTIONS} inline />
            <Show when={mode === 'yearLevel'}>
              <FormSelect control={control} id="ddlEnrollYearLevel" name="yearLevelId" label="Year Level" placeholder="Select year level" options={yearLevelOptions} searchable={false} required />
            </Show>
            <Show when={mode === 'pick'}>
              <FormSpan>
                <FormMultiSelect control={control} id="ddlEnrollSeminarians" name="seminarianIds" label="Seminarians" placeholder="Select seminarians" options={candidates} required />
              </FormSpan>
            </Show>
          </FormGrid>
        </Form>
        <SecondaryCard id="cardEnrolled" title={`Enrolled (${String(enrolled.length)})`}>
          <Show when={enrolled.length > 0} fallback={<EmptyState compact title="Nobody Enrolled Yet" />}>
            <Stack gap={2}>
              {enrolled.map((row) => (
                <Row key={row.seminarianId} justify="between" gap={3}>
                  <Stack gap={0}>
                    <Text weight="semibold">{row.name}</Text>
                    <Text size="xs" tone="muted">{row.yearLevel ?? ''}{gradeText(row) ? ` · Grade ${gradeText(row)}` : ''}</Text>
                  </Stack>
                  <IconButton id={`ibtnRemoveEnrollment${String(row.seminarianId)}`} label={`Remove ${row.name}`} tone="danger" size="sm" icon={<Icon as={UserMinus} />} onClick={() => { setToRemove(row) }} />
                </Row>
              ))}
            </Stack>
          </Show>
        </SecondaryCard>
      </Stack>
      <ConfirmDialog
        id="dlgRemoveEnrollment"
        open={toRemove !== null}
        title="Remove From Course"
        message={`Remove ${toRemove?.name ?? 'this seminarian'} from ${course?.courseCode ?? 'the course'}? His grade in this course is removed too.`}
        confirmLabel="Remove"
        tone="danger"
        loading={unenroll.isPending}
        onConfirm={handleRemove}
        onCancel={() => { setToRemove(null) }}
      />
    </Modal>
  )
  //#endregion
}
