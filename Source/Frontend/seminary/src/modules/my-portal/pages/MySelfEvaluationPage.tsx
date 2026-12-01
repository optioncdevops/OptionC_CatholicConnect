import { useEffect, useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { ClipboardCheck, Flag, Save, Send, X } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormSelect, FormSpan, FormTextarea } from '@app/components/formControls'
import { PageHeader, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon, PageSpinner } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useMySelfEvaluation, useSaveSelfEvaluation } from '../hooks/useMyPortal'
import type { SelfEvaluationValues } from '../types/MyPortal.types'
import { MY_PORTAL_PATHS, RATING_OPTIONS, toSelfInput, toSelfValues } from '../utils/myPortalUtils'
import { MY_PORTAL_FIELD_LIMITS, selfEvaluationSchema } from '../validators/MyPortal.validator'

const PAGE_TITLE = 'Self-Evaluation'

/**
 * His self-evaluation of one cycle: the four dimensions with a guiding question, his own rating (1 to 5) and narrative, and the review of last year's goals.
 * Save Draft keeps what he typed; Submit locks it and lets his Formator send the draft to faculty review.
 */
export default function MySelfEvaluationPage() {
  //#region Hooks
  const navigate = useNavigate()
  const id = (useLocation().state as { id?: number } | null)?.id
  const { data, isLoading, error } = useMySelfEvaluation(id)
  const save = useSaveSelfEvaluation()
  //#endregion

  //#region States
  const [saveError, setSaveError] = useState<string>()
  const [confirming, setConfirming] = useState(false)
  //#endregion

  //#region Form
  const { control, handleSubmit, reset, getValues, formState: { isDirty } } = useForm<SelfEvaluationValues>({ resolver: zodResolver(selfEvaluationSchema), mode: 'onBlur', defaultValues: toSelfValues(undefined) })
  const locked = data?.locked ?? true
  //#endregion

  //#region Effects
  useEffect(() => { reset(toSelfValues(data)) }, [data, reset])
  //#endregion

  //#region Handlers
  const run = (submit: boolean) => {
    if (!id) return
    setSaveError(undefined)
    save.mutate({ id, input: toSelfInput(getValues()), submit }, {
      onSuccess: (result) => {
        notify.result(PAGE_TITLE, result)
        setConfirming(false)
        if (submit) void navigate(MY_PORTAL_PATHS.evaluations)
        else reset(getValues())
      },
      onError: (e) => { setConfirming(false); setSaveError(errorMessage(e)) },
    })
  }
  const submit = handleSubmit(() => { setConfirming(true) }, (errors) => { notify.error(PAGE_TITLE, collectFieldErrorMessages(errors)) })
  //#endregion

  //#region Render
  if (!id) return <Navigate to={MY_PORTAL_PATHS.evaluations} replace />
  if (isLoading) return <PageSpinner />
  return (
    <Stack gap={5}>
      <PageHeader
        id="txtPageTitle"
        title={data ? `${PAGE_TITLE} · ${data.cycle}` : PAGE_TITLE}
        breadcrumbs={[{ label: 'My Evaluations', to: MY_PORTAL_PATHS.evaluations }, { label: PAGE_TITLE }]}
        actions={data ? <Badge tone={data.status === 'Pending' ? 'warning' : 'success'} dot>{data.status}</Badge> : undefined}
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={data?.status === 'Waived'}>
        <Alert tone="info" title="Self-Evaluation Waived">{data?.waiveReason}</Alert>
      </Show>
      <Show when={data?.status === 'Submitted'}>
        <Alert tone="success" title="Submitted">You submitted it on {formatDate(data?.submittedOn)}; it can no longer change.</Alert>
      </Show>
      <Show when={data && !locked && data.selfDue}>
        <Alert tone="warning" title="Due Date">Please submit by {formatDate(data?.selfDue)}.</Alert>
      </Show>
      <Show when={!locked}>
        <FormRequiredNote id="txtRequiredNote" />
      </Show>
      {data ? (
        <Form id="formSelfEvaluation" onSubmit={(e) => { void submit(e) }} error={saveError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={save.isPending} readOnly={locked}>
          {data.dimensions.map((dimension, index) => (
            <FormSection key={dimension.name} id={`section${dimension.name}`} title={dimension.name} description={dimension.question} icon={<Icon as={ClipboardCheck} />}>
              <FormGrid cols={3}>
                <FormSelect control={control} id={`ddlRating${dimension.name}`} name={`dimensions.${index}.rating`} label="My Rating" placeholder="Select my rating" options={RATING_OPTIONS} searchable={false} hint="1 Not Yet Evident to 5 Exemplary." required />
                <FormSpan>
                  <FormTextarea control={control} id={`txtaNarrative${dimension.name}`} name={`dimensions.${index}.narrative`} label="Narrative" placeholder="Enter narrative" rows={4} maxLength={MY_PORTAL_FIELD_LIMITS.narrative} showCount required />
                </FormSpan>
              </FormGrid>
            </FormSection>
          ))}
          <FormSection id="sectionGoalsReview" title="Goals Review" description="How did last year's goals go?" icon={<Icon as={Flag} />}>
            <Stack gap={3}>
              <Text size="sm" tone="muted">Last year's goals: {data.lastYearGoals || '-'}</Text>
              <FormTextarea control={control} id="txtaGoalsReview" name="goalsReview" label="Goals Review" placeholder="Enter goals review" rows={4} maxLength={MY_PORTAL_FIELD_LIMITS.goals} showCount required />
            </Stack>
          </FormSection>
          <Show when={!locked}>
            <FormActions>
              <Button id="btnSubmitSelfEvaluation" type="submit" startIcon={<Icon as={Send} />} loading={save.isPending && confirming}>Submit</Button>
              <Button id="btnSaveSelfDraft" variant="secondary" startIcon={<Icon as={Save} />} loading={save.isPending && !confirming} onClick={() => { run(false) }}>Save Draft</Button>
              <Button id="btnCancelSelfEvaluation" variant="outline" startIcon={<Icon as={X} />} onClick={() => { void navigate(MY_PORTAL_PATHS.evaluations) }}>Cancel</Button>
            </FormActions>
          </Show>
        </Form>
      ) : null}
      <ConfirmDialog
        id="dlgSubmitSelfEvaluation"
        open={confirming}
        title="Submit Self-Evaluation"
        message="Once submitted, your self-evaluation is locked and goes to your Formator."
        confirmLabel="Submit"
        confirmIcon={<Icon as={Send} />}
        loading={save.isPending}
        onConfirm={() => { run(true) }}
        onCancel={() => { setConfirming(false) }}
      />
    </Stack>
  )
  //#endregion
}
