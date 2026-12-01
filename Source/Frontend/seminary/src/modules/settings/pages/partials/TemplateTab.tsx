import { useEffect, useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { Copy, Pencil, X } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { Form, FormTextarea } from '@app/components/formControls'
import { Grid, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, Icon, PrimaryCard, SecondaryCard } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useSettingsChange } from '../../hooks/useSettings'
import { settingsService } from '../../services/settingsService'
import type { CriteriaValues, EvaluationTemplate } from '../../types/Settings.types'
import { criteriaToText, textToCriteria } from '../../utils/settingsUtils'
import { SETTINGS_FIELD_LIMITS, criteriaSchema } from '../../validators/Settings.validator'
import { SettingsFormModal } from './SettingsFormModal'

const TITLE = 'Evaluation Form Template'

/**
 * The evaluation form every annual and mid-year evaluation uses: the four dimensions with their criteria, the rating scale, the narrative fields, the
 * development goals and the recommendations. A change is saved as a new version; the cycles already open keep the version they started with.
 */
export function TemplateTab({ template }: { template: EvaluationTemplate }) {
  //#region Hooks
  const save = useSettingsChange((criteria: Record<string, string[]>) => settingsService.saveTemplateVersion(criteria))
  //#endregion

  //#region States
  const [draft, setDraft] = useState<Record<string, string[]> | null>(null)
  const [editing, setEditing] = useState<string | null>(null)
  //#endregion

  //#region Form
  const { control, handleSubmit, reset } = useForm<CriteriaValues>({ resolver: zodResolver(criteriaSchema), mode: 'onBlur', defaultValues: { criteria: '' } })
  const criteriaOf = (name: string) => draft?.[name] ?? template.dimensions.find((dimension) => dimension.name === name)?.criteria ?? []
  //#endregion

  //#region Effects
  useEffect(() => {
    if (editing) reset({ criteria: criteriaToText(draft?.[editing] ?? template.dimensions.find((dimension) => dimension.name === editing)?.criteria ?? []) })
  }, [editing, draft, template, reset])
  //#endregion

  //#region Handlers
  const submit = handleSubmit((values) => {
    if (!editing) return
    setDraft({ ...Object.fromEntries(template.dimensions.map((dimension) => [dimension.name, criteriaOf(dimension.name)])), [editing]: textToCriteria(values.criteria) })
    setEditing(null)
  }, (errors) => { notify.error(TITLE, collectFieldErrorMessages(errors)) })

  const handleSaveVersion = () => {
    if (!draft) return
    save.mutate(draft, {
      onSuccess: (result) => { notify.result(TITLE, result); setDraft(null) },
      onError: (e) => { notify.failure(TITLE, e) },
    })
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <PrimaryCard
        id="cardTemplateVersion"
        title={`Version ${String(template.version)}`}
        description={`In use since ${formatDate(template.savedOn)}. Open cycles keep the version they started with.`}
        actions={(
          <Row gap={2}>
            <Badge tone="success" dot>In Use</Badge>
            <Show when={draft}>
              <Badge tone="warning" dot>Unsaved Changes</Badge>
              <Button id="btnDiscardTemplate" size="sm" variant="outline" startIcon={<Icon as={X} />} onClick={() => { setDraft(null) }}>Cancel</Button>
            </Show>
            <Button id="btnSaveTemplateVersion" size="sm" startIcon={<Icon as={Copy} />} disabled={!draft} loading={save.isPending} onClick={handleSaveVersion}>Save As New Version</Button>
          </Row>
        )}
      >
        <Stack gap={4}>
          <Stack gap={2}>
            <Text weight="semibold">Rating Scale</Text>
            <Row gap={2} wrap>{template.ratingScale.map((rating) => <Badge key={rating} tone="primary">{rating}</Badge>)}</Row>
          </Stack>
          <Grid cols={2}>
            {template.dimensions.map((dimension) => (
              <SecondaryCard
                key={dimension.name}
                id={`cardDimension${dimension.name}`}
                title={dimension.name}
                actions={<Button id={`btnEditCriteria${dimension.name}`} size="xs" variant="outline" startIcon={<Icon as={Pencil} />} onClick={() => { setEditing(dimension.name) }}>Edit Criteria</Button>}
              >
                <Stack gap={2}>
                  <Show when={dimension.name === 'Spiritual'}>
                    <Alert tone="warning" title="Observable Practice Only">Never internal-forum content.</Alert>
                  </Show>
                  <Show when={dimension.name === 'Intellectual'}>
                    <Text size="xs" tone="muted">The academic summary (courses, credit hours, grades) is filled in from Academics.</Text>
                  </Show>
                  <Show when={dimension.name === 'Pastoral'}>
                    <Text size="xs" tone="muted">The reviewed internship evaluations are linked from Internships.</Text>
                  </Show>
                  {criteriaOf(dimension.name).map((criterion, index) => <Text key={criterion}>{index + 1}. {criterion}</Text>)}
                  <Text size="xs" tone="muted">Then: {template.narrativeFields.join(', ')}.</Text>
                </Stack>
              </SecondaryCard>
            ))}
          </Grid>
          <SecondaryCard id="cardDevelopmentGoals" title="Development Goals">
            <Text>Goals for the coming year; last year's goals are shown for review.</Text>
          </SecondaryCard>
          <SecondaryCard id="cardRecommendations" title="Recommendation (Admin Step)">
            <Row gap={2} wrap>{template.recommendations.map((recommendation) => <Badge key={recommendation}>{recommendation}</Badge>)}</Row>
          </SecondaryCard>
        </Stack>
      </PrimaryCard>
      <SettingsFormModal id="dlgCriteria" formId="formCriteria" open={editing !== null} title={`Edit Criteria · ${editing ?? ''}`} saving={false} onClose={() => { setEditing(null) }}>
        <Form id="formCriteria" onSubmit={(e) => { void submit(e) }}>
          <FormTextarea control={control} id="txtaCriteria" name="criteria" label="Criteria" placeholder="Enter one criterion per line" rows={8} maxLength={SETTINGS_FIELD_LIMITS.criteria} hint="One criterion per line; each is rated on the scale above." required />
        </Form>
      </SettingsFormModal>
    </Stack>
  )
  //#endregion
}
