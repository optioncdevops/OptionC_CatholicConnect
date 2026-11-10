import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Activity, Building2, Church, Languages, MapPin, Save, Undo2, UserRound, X } from 'lucide-react'
import { useForm } from 'react-hook-form'
import { useNavigate, useParams } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import {
  Form, FormActions, FormCheckbox, FormCheckboxGroup, FormFileUpload, FormGrid, FormMultiSelect, FormNativeSelect, FormSection, FormSelect, FormSpan, FormSwitch, FormTagInput, FormTextField, FormTextarea,
} from '@app/components/form'
import { notify } from '@app/components/feedback'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { PARISH_STATUSES } from '@app/types/parish'
import { useParish, useParishOptions, useSaveParish } from '../hooks/useParishes'
import { EMPTY_PARISH, parishSchema, toFormValues, toInput, type ParishFormValues } from '../schema'

const asOptions = (list: string[]) => list.map((value) => ({ value, label: value }))

/** Create (`/parishes/new`) and edit (`/parishes/:id/edit`) share this page; the sample shows every form control wired to react-hook-form + zod. */
export default function ParishFormPage() {
  const { id } = useParams()
  const navigate = useNavigate()
  const existing = useParish(id)
  const save = useSaveParish(id)
  const options = useParishOptions()
  const pageTitle = id ? 'Edit Parish' : 'Add Parish'
  const [formError, setFormError] = useState<string>()

  const { control, handleSubmit, formState: { isSubmitting, isDirty } } = useForm<ParishFormValues>({
    resolver: zodResolver(parishSchema),
    defaultValues: EMPTY_PARISH,
    // In edit mode the form is filled once the record arrives.
    values: existing.data ? toFormValues(existing.data) : undefined,
  })

  const submit = handleSubmit(async (values) => {
    setFormError(undefined)
    try {
      const saved = await save.mutateAsync(toInput(values))
      notify.result(pageTitle, saved)
      void navigate(`/parishes/${saved.data.id}`)
    } catch (e) {
      setFormError(errorMessage(e))
    }
  })

  if ((id && existing.isLoading) || options.isLoading) return <PageSpinner />
  if (id && existing.error) return <Alert tone="danger" title={pageTitle}>{errorMessage(existing.error)}</Alert>
  if (options.error) return <Alert tone="danger" title={pageTitle}>{errorMessage(options.error)}</Alert>
  const { dioceses = [], languages = [], services = [] } = options.data ?? {}

  return (
    <Stack gap={6}>
      <PageHeader
        title={pageTitle}
        breadcrumbs={[{ label: 'Home', to: '/' }, { label: 'Parishes', to: '/parishes' }, { label: id ? 'Edit' : 'New' }]}
      />
      <Form onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={pageTitle}>
        <FormSection title="Parish" description="Name, place and pastor.">
          <FormGrid>
            <FormSpan><FormTextField control={control} name="name" label="Parish Name" startIcon={<Icon as={Church} />} required placeholder="St. Mary Parish" /></FormSpan>
            <FormSelect control={control} name="dioceseId" label="Diocese" startIcon={<Icon as={Building2} />} required placeholder="Select a diocese" options={dioceses.map((d) => ({ value: d.id, label: d.name }))} />
            <FormTextField control={control} name="city" label="City" startIcon={<Icon as={MapPin} />} required />
            <FormTextField control={control} name="priest" label="Pastor" startIcon={<Icon as={UserRound} />} required />
            <FormTextField control={control} name="foundedOn" label="Founded On" type="date" required />
          </FormGrid>
        </FormSection>

        <FormSection title="Contact And Size">
          <FormGrid cols={3}>
            <FormTextField control={control} name="email" label="Email" type="email" required />
            <FormTextField control={control} name="phone" label="Phone" type="tel" required />
            <FormTextField control={control} name="members" label="Members" type="number" min={0} required />
            <FormNativeSelect control={control} name="status" label="Status" startIcon={<Icon as={Activity} />} options={PARISH_STATUSES.map((s) => ({ value: s, label: s }))} />
          </FormGrid>
        </FormSection>

        <FormSection title="Community">
          <FormGrid>
            <FormMultiSelect control={control} name="languages" label="Mass Languages" startIcon={<Icon as={Languages} />} required options={asOptions(languages)} />
            <FormTagInput control={control} name="tags" label="Tags" maxTags={6} />
            <FormSpan><FormCheckboxGroup control={control} name="services" legend="Services Offered" inline options={asOptions(services)} /></FormSpan>
            <FormSpan><FormTextarea control={control} name="description" label="About The Parish" maxLength={500} showCount /></FormSpan>
          </FormGrid>
        </FormSection>

        <FormSection title="Documents">
          <FormFileUpload control={control} name="documents" label="Registration Documents" multiple />
        </FormSection>

        <FormSection title="Settings">
          <FormSwitch control={control} name="notify" label="Notify The Pastor By Email" description="Sends a confirmation after the record is saved." />
          <FormCheckbox control={control} name="confirmed" label="I Confirm The Details Above Are Correct" />
        </FormSection>

        <FormActions>
          <Show when={isDirty}><Button startIcon={<Icon as={Undo2} />} variant="ghost" onClick={() => { void navigate('/parishes') }}>Discard</Button></Show>
          <Button startIcon={<Icon as={X} />} variant="outline" onClick={() => { void navigate('/parishes') }}>Cancel</Button>
          <Button startIcon={<Icon as={Save} />} type="submit" loading={isSubmitting}>{id ? 'Save Changes' : 'Create Parish'}</Button>
        </FormActions>
      </Form>
    </Stack>
  )
}
