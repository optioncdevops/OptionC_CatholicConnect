import { useMemo, useState } from 'react'
import { Eye, Printer, Tags } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { NativeSelect, SegmentedControl, FormPanelSection } from '@app/components/form'
import { FilterAction, FilterBar, Show, Text } from '@app/components/layout'
import { Alert, Button, Icon, SecondaryCard } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { idToText, toPositiveInt } from '@app/utilities/valueConvert'
import { useBadgePeople, useBadgeTemplates, usePreviewBadge, usePrintBadges } from '../../hooks/useBadges'
import type { BadgePerson, BadgeRoleFilter } from '../../types/Badge.types'
import { BADGE_ROLE_FILTERS, badgeTemplatesPath, mergeSelection, openBadgeDocument, toBadgePeopleQuery, toBadgeTemplateOptions } from '../../utils/badgeUtils'
import { BADGE_MESSAGES, validateBadgeSelection } from '../../validators/Badge.validator'

export interface BadgesPanelProps {
  /** The event whose badges are printed. */
  eventId: number
  /** The title of the page the panel sits on: the title of every toast and alert (rule F-11). */
  pageTitle: string
}

/**
 * The Badges section of the Registrations page (Print Badges): the people of one event who can get a badge, the participants (the attendees) and the speakers. The people list is paged,
 * searched (start of a name) and sorted on the server (the column ids `name` and `role` are the sort keys the API whitelists) and filtered by role; the people chosen are kept by key
 * across pages (at most 200 per print). Preview Badge and Print Badges ask the API for the printable document and open it in a new tab, where the person uses the browser's Print; a
 * Completed event does not lock badges. Print Badges needs Write (the API refuses a Read Only role), Preview Badge does not. Badge Templates opens the template list.
 */
export function BadgesPanel({ eventId, pageTitle }: BadgesPanelProps) {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/badges')
  const preview = usePreviewBadge()
  const print = usePrintBadges()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [roleFilter, setRoleFilter] = useState<BadgeRoleFilter>('all')
  const [templateText, setTemplateText] = useState<string | null>(null)
  const [selectedKeys, setSelectedKeys] = useState<string[]>([])
  const people = useBadgePeople(toBadgePeopleQuery(eventId, roleFilter, state))
  const templates = useBadgeTemplates(eventId)
  //#endregion

  //#region Functions
  const templateOptions = useMemo(() => toBadgeTemplateOptions(templates.data?.items), [templates.data])
  const chosenTemplate = templateText ?? idToText(templates.data?.items[0]?.id)
  const templateId = toPositiveInt(chosenTemplate)
  //#endregion

  //#region Handlers
  const changeRole = (filter: BadgeRoleFilter) => {
    setRoleFilter(filter)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const changeSelection = (rows: BadgePerson[]) => {
    setSelectedKeys((current) => mergeSelection(current, people.data?.items ?? [], rows))
  }

  const previewBadge = () => {
    if (templateId === undefined) { notify.warning(pageTitle, BADGE_MESSAGES.templateRequired); return }
    preview.mutate({ eventId, templateId }, {
      onSuccess: openBadgeDocument,
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }

  const printBadges = () => {
    if (templateId === undefined) { notify.warning(pageTitle, BADGE_MESSAGES.templateRequired); return }
    const problem = validateBadgeSelection(selectedKeys.length)
    if (problem) { notify.warning(pageTitle, problem); return }
    print.mutate({ eventId, templateId, keys: selectedKeys }, {
      onSuccess: openBadgeDocument,
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<BadgePerson>[]>(() => [
    { id: 'name', header: 'Name', accessorKey: 'name' },
    { id: 'email', header: 'Email', accessorFn: (row) => row.email ?? '-', enableSorting: false },
    { id: 'role', header: 'Role', accessorKey: 'role' },
  ], [])
  //#endregion

  //#region Render
  return (
    <FormPanelSection id="sectionBadges" title="Badges">
      <Show when={people.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(people.error)}</Alert>
      </Show>
      <Show when={templates.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(templates.error)}</Alert>
      </Show>
      <SecondaryCard id="sectionBadgeOptions" title="Badge Options">
        <FilterBar cols={3}>
          <NativeSelect
            id="ddlBadgeTemplate"
            label="Badge Template"
            placeholder="Select badge template"
            options={templateOptions}
            value={chosenTemplate}
            onChange={(e) => { setTemplateText(e.target.value) }}
          />
          <FilterAction>
            <Button id="btnPreviewBadge" variant="outline" startIcon={<Icon as={Eye} />} loading={preview.isPending} onClick={previewBadge}>Preview Badge In New Tab</Button>
            <Show when={access.canWrite}>
              <Button id="btnPrintBadges" startIcon={<Icon as={Printer} />} loading={print.isPending} disabled={selectedKeys.length === 0} onClick={printBadges}>Print Badges</Button>
            </Show>
          </FilterAction>
        </FilterBar>
      </SecondaryCard>
      <SecondaryCard
        actions={<Button id="btnBadgeTemplates" variant="outline" startIcon={<Icon as={Tags} />} onClick={() => { void navigate(badgeTemplatesPath(eventId)) }}>Badge Templates</Button>}
        flush
      >
        <DataTable
          id="tblBadgePeople"
          embedded
          filters={(
            <>
              <SegmentedControl id="filterBadgeRole" label="Role" options={BADGE_ROLE_FILTERS} value={roleFilter} onChange={changeRole} />
              <FilterAction inline>
                <Text id="txtBadgeSelectedCount" tone="muted">{selectedKeys.length === 0 ? `0 Selected: ${BADGE_MESSAGES.selectionRange}` : `${String(selectedKeys.length)} Selected`}</Text>
              </FilterAction>
            </>
          )}
          columns={columns}
          data={people.data?.items ?? []}
          getRowId={(row) => row.key}
          loading={people.isLoading || people.isFetching}
          selectable
          onSelectionChange={changeSelection}
          emptyTitle="No People Found"
          emptyDescription="Try a different search or role. Participants are the attendees of the event."
          server={{ total: people.data?.totalCount ?? 0, state, onStateChange: setState }}
        />
      </SecondaryCard>
    </FormPanelSection>
  )
  //#endregion
}
