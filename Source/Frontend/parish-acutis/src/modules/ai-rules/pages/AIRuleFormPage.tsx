import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormSelect, FormSpan, FormSwitch, FormTextField, FormTextarea } from '@app/components/formControls'
import { Fact, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useAIRule, useCreateAIRule, useUpdateAIRule } from '../hooks/useAIRules'
import type { AIRuleFormValues } from '../types/AIRule.types'
import {
  AI_RULE_CATEGORY_OPTIONS, AI_RULE_EFFECT_OPTIONS, AI_RULE_PATHS, AI_RULE_PORTAL_OPTIONS, AI_RULE_SENSITIVITY_OPTIONS, AI_RULE_SUBJECT_OPTIONS, AI_RULE_VERB_OPTIONS, aiRuleIdFromState, emptyAIRule,
  toCreateInput, toFormValues, toUpdateInput,
} from '../utils/aiRuleUtils'
import { AI_RULE_FIELD_LIMITS, aiRuleSchema, effectNeedsMessage } from '../validators/AIRule.validator'

/**
 * Add (`/add-ai-rule`) and edit (`/edit-ai-rule`, the id in `location.state`) a staff rule. The code is typed on an add and shown read-only on an edit (it never changes); an add can also set the rule
 * active or not. A locked baseline rule opens read-only with an explanation: the API refuses any change of it (403). The message the user sees is required for the effects Deny, Require Confirmation
 * and Refuse. There is no delete.
 */
export default function AIRuleFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { pathname, state: routeState } = useLocation()
  const isEdit = pathname === AI_RULE_PATHS.edit
  const id = isEdit ? aiRuleIdFromState(routeState) : undefined
  const access = useFeatureAccess(AI_RULE_PATHS.list)
  const existing = useAIRule(id)
  const create = useCreateAIRule()
  const update = useUpdateAIRule()
  //#endregion

  //#region States
  const pageTitle = isEdit ? 'Edit AI Rule' : 'Add AI Rule'
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const schema = useMemo(() => aiRuleSchema(isEdit), [isEdit])
  const values = useMemo(() => (existing.data ? toFormValues(existing.data) : undefined), [existing.data])
  const { control, handleSubmit, formState: { isDirty, isSubmitting } } = useForm<AIRuleFormValues>({
    resolver: zodResolver(schema),
    defaultValues: emptyAIRule(),
    values,
  })
  const effect = useWatch({ control, name: 'effect' })
  //#endregion

  //#region Functions
  const isLocked = existing.data?.isLocked === true
  const canSave = access.canWrite && !isLocked
  //#endregion

  //#region Handlers
  const handleValid = async (formValues: AIRuleFormValues) => {
    setFormError(undefined)
    try {
      if (isEdit) {
        if (id === undefined) return
        notify.result(pageTitle, await update.mutateAsync(toUpdateInput(id, formValues)))
      } else {
        notify.result(pageTitle, await create.mutateAsync(toCreateInput(formValues)))
      }
      void navigate(AI_RULE_PATHS.list)
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<AIRuleFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }

  const handleCancel = () => { void navigate(AI_RULE_PATHS.list) }
  //#endregion

  //#region Render
  if (isEdit && id === undefined) return <Navigate to={AI_RULE_PATHS.list} replace />
  if (!isEdit && !access.canWrite) return <Navigate to={AI_RULE_PATHS.list} replace />
  if (isEdit && existing.isLoading) return <PageSpinner />
  if (isEdit && existing.error) return <Alert tone="danger" title={pageTitle}>{errorMessage(existing.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={pageTitle} />
      <Show when={isLocked}>
        <Alert tone="info" title="Locked Rule">This rule is part of the locked baseline. It can be read here but it cannot be edited or switched off from this screen.</Alert>
      </Show>
      <Form id="formAIRule" readOnly={!canSave} onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle} dirty={isDirty} submitting={isSubmitting}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionRule" title="Rule">
          <FormGrid cols={3}>
            <Show
              when={isEdit}
              fallback={<FormTextField id="txtRuleCode" control={control} name="code" label="Code" required autoFocus placeholder="Enter code" maxLength={AI_RULE_FIELD_LIMITS.code} autoComplete="off" hint="Capital letters, digits and the underscore only. The code cannot be changed after saving." />}
            >
              <Fact id="txtRuleCodeFixed" label="Code" value={existing.data?.code} />
            </Show>
            <FormSelect id="ddlRuleCategory" control={control} name="category" label="Category" required clearable={false} searchable={false} placeholder="Select category" options={[...AI_RULE_CATEGORY_OPTIONS]} />
            <FormSelect id="ddlRuleEffect" control={control} name="effect" label="Effect" required clearable={false} searchable={false} placeholder="Select effect" options={[...AI_RULE_EFFECT_OPTIONS]} hint="The strongest effect wins when several rules apply." />
            <FormSelect id="ddlRuleSubject" control={control} name="subject" label="Subject" required clearable={false} searchable={false} placeholder="Select subject" options={[...AI_RULE_SUBJECT_OPTIONS]} />
            <FormSelect id="ddlRulePortal" control={control} name="portalScope" label="Portal" searchable={false} placeholder="All portals" options={[...AI_RULE_PORTAL_OPTIONS]} hint="Leave empty for a rule that applies to every portal." />
            <Show when={!isEdit}>
              <FormSwitch id="chkRuleActive" control={control} name="isActive" label="Active" fieldAligned description="An inactive rule is stored but the assistant does not follow it." />
            </Show>
          </FormGrid>
        </FormSection>

        <FormSection id="sectionAppliesTo" title="Applies To" description="Narrow the rule to some steps. Leave everything empty for a rule that applies to every step.">
          <FormGrid cols={3}>
            <FormSelect id="ddlRuleVerb" control={control} name="appliesToVerb" label="Verb" searchable={false} placeholder="Any verb" options={[...AI_RULE_VERB_OPTIONS]} />
            <FormSelect id="ddlRuleMinSensitivity" control={control} name="minSensitivity" label="Least Sensitivity" searchable={false} placeholder="Any sensitivity" options={[...AI_RULE_SENSITIVITY_OPTIONS]} hint="The rule applies to data of this sensitivity and above." />
            <FormSwitch id="chkRuleAppliesToChange" control={control} name="appliesToChange" label="Changes" fieldAligned description="Applies to steps that change data." />
            <FormSwitch id="chkRuleAppliesToDestructive" control={control} name="appliesToDestructive" label="Destructive Steps" fieldAligned description="Applies to steps that delete or cannot be undone." />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionText" title="Text">
          <FormGrid cols={3}>
            <FormSpan>
              <FormTextarea id="txtaRuleInstruction" control={control} name="instructionEn" label="Instruction" required rows={3} placeholder="Enter instruction" maxLength={AI_RULE_FIELD_LIMITS.instruction} showCount hint="The short line the assistant reads. One line, without the | character." />
            </FormSpan>
            <FormSpan span={2}>
              <FormTextarea id="txtaRuleMessageEn" control={control} name="messageEn" label="Message (English)" required={effectNeedsMessage(effect)} rows={3} placeholder="Enter message in English" maxLength={AI_RULE_FIELD_LIMITS.message} showCount hint="What the user sees when the rule stops a step." />
            </FormSpan>
            <FormSpan span={2}>
              <FormTextarea id="txtaRuleMessageEs" control={control} name="messageEs" label="Message (Spanish)" rows={3} placeholder="Enter message in Spanish" maxLength={AI_RULE_FIELD_LIMITS.message} showCount />
            </FormSpan>
          </FormGrid>
        </FormSection>

        <FormActions>
          <Show when={canSave}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveAIRule" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelAIRule" variant="outline" onClick={handleCancel}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}
