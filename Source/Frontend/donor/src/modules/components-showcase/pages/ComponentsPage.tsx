import { useMemo, useState } from 'react'
import { Bell, Mail, Plus, Search, Trash2 } from 'lucide-react'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import {
  Checkbox, CheckboxGroup, DateRangeField, FileUpload, MultiSelect, NativeSelect, RadioGroup, RichTextEditor, SegmentedControl, Select, Switch, TagInput, TextField, TextareaField,
  type DateRange,
} from '@app/components/form'
import { Divider, Fact, Grid, PageHeader, Row, Stack, Text } from '@app/components/layout'
import { Alert, Avatar, Badge, type BadgeTone, Button, PrimaryCard, SecondaryCard, TertiaryCard, ConfirmDialog, EmptyState, Icon, IconButton, LabelSheet, LinkButton, MenuDropdown, Modal, PrintableDocument, PrintableTable, ProgressBar, RichTextView, Skeleton, Spinner, Stepper, Tabs, Tooltip, type TabItem } from '@app/components/ui'
import { useDisclosure } from '@app/hooks/useDisclosure'
import { DEMO_ROWS, LANGUAGES, type DemoRow, type DemoStatus } from '@mocks/showcase'
import { API_MESSAGES } from '@mocks/messages'

const DEMO_TONE: Record<DemoStatus, BadgeTone> = { Active: 'success', Pending: 'warning', Inactive: 'neutral' }

type TabKey = 'basics' | 'forms' | 'tables' | 'overlays'
const TABS: TabItem<TabKey>[] = [
  { key: 'basics', label: 'Buttons And Feedback' },
  { key: 'forms', label: 'Form Controls' },
  { key: 'tables', label: 'Data Table' },
  { key: 'overlays', label: 'Overlays' },
]
const options = (list: string[]) => list.map((value) => ({ value, label: value }))

function BasicsTab() {
  return (
    <Stack gap={6}>
      <PrimaryCard title="Cards" description="Three levels, from the outside in: a primary card holds a whole section of a screen, a secondary card a group inside it, a tertiary card one item inside that.">
        <SecondaryCard title="Secondary Card" description="A group of related content inside a primary card.">
          <Grid cols={2}>
            <TertiaryCard title="Tertiary Card"><Text size="sm">One item inside a secondary card.</Text></TertiaryCard>
            <TertiaryCard title="Another Tertiary Card"><Text size="sm">Items sit side by side in a grid.</Text></TertiaryCard>
          </Grid>
        </SecondaryCard>
      </PrimaryCard>
      <PrimaryCard title="Buttons">
        <Stack gap={4}>
          <Row wrap>
            <Button>Primary</Button>
            <Button variant="secondary">Secondary</Button>
            <Button variant="outline">Outline</Button>
            <Button variant="ghost">Ghost</Button>
            <Button variant="danger">Danger</Button>
            <Button variant="success">Success</Button>
            <LinkButton onClick={() => { notify.info('Link Button', 'Opened.') }}>Link Button</LinkButton>
          </Row>
          <Row wrap>
            <Button size="sm">Small</Button>
            <Button size="lg">Large</Button>
            <Button loading>Saving</Button>
            <Button disabled>Disabled</Button>
            <Button startIcon={<Icon as={Plus} />}>With Icon</Button>
            <IconButton label="Notifications" icon={<Icon as={Bell} size="md" />} />
            <Tooltip text="Tooltip on hover or focus"><Button variant="outline">Hover Me</Button></Tooltip>
          </Row>
        </Stack>
      </PrimaryCard>
      <Grid cols={2}>
        <PrimaryCard title="Badges And Avatars">
          <Stack gap={4}>
            <Row wrap gap={2}>
              <Badge>Neutral</Badge><Badge tone="primary">Primary</Badge><Badge tone="success" dot>Success</Badge><Badge tone="warning" dot>Warning</Badge>
              <Badge tone="danger" dot>Danger</Badge><Badge tone="info">Info</Badge><Badge tone="gold">Gold</Badge>
            </Row>
            <Row><Avatar name="Maria Lopez" size="sm" /><Avatar name="Paul Nguyen" /><Avatar name="Thomas Reed" size="lg" /></Row>
            <Grid cols={3}><Fact label="Patron" value="Saint Mary" /><Fact label="City" value="Springfield" /><Fact label="Website" /></Grid>
          </Stack>
        </PrimaryCard>
        <PrimaryCard title="Progress And Loading">
          <Stack gap={4}>
            <ProgressBar value={72} label="Fund Goal" showValue />
            <ProgressBar value={35} label="Volunteers" tone="warning" showValue />
            <Stepper steps={['Details', 'Contacts', 'Review']} current={1} />
            <Row><Spinner /><Skeleton width="md" /></Row>
          </Stack>
        </PrimaryCard>
      </Grid>
      <Grid cols={2}>
        <Alert tone="info" title="Information">{API_MESSAGES.dataRetrieved}</Alert>
        <Alert tone="success" title="Saved">{API_MESSAGES.updated}</Alert>
        <Alert tone="warning" title="Check This">{API_MESSAGES.exist}</Alert>
        <Alert tone="danger" title="Could Not Save">{API_MESSAGES.saveFailed}</Alert>
      </Grid>
      <PrimaryCard title="Toasts And Empty State">
        <Stack gap={4}>
          <Row wrap>
            <Button variant="outline" onClick={() => { notify.success('Components', API_MESSAGES.saved) }}>Success Toast</Button>
            <Button variant="outline" onClick={() => { notify.error('Components', API_MESSAGES.unknownError) }}>Error Toast</Button>
            <Button variant="outline" onClick={() => { notify.info('Components', API_MESSAGES.dataRetrieved) }}>Info Toast</Button>
          </Row>
          <Divider />
          <EmptyState title="No Donations Yet" description="Donations appear here once the first gift is recorded." action={<Button size="sm">Record A Donation</Button>} />
        </Stack>
      </PrimaryCard>
      <PrimaryCard title="Printable Document" description="A certificate or letter: only the sheet is printed, in black on white.">
        <PrintableDocument
          id="docSample"
          printButtonId="btnPrintSample"
          title="Certificate Of Membership"
          letterhead={['Saint Example Parish', '1 Church Street, Springfield']}
          intro="This is to certify that the person named below is registered in this parish."
          fields={[{ label: 'Name', value: 'Jane Example' }, { label: 'Registered On', value: '01 Jan 2020' }, { label: 'Family', value: 'Example' }, { label: 'Id', value: 'M-1' }]}
          issued="Issued On 12 Nov 2026"
          signatures={[{ label: 'Parish Priest' }, { label: 'Parish Seal' }]}
        />
      </PrimaryCard>
      <PrimaryCard title="Printable Table" description="A report: the letterhead, the title, the filters, the rows and the printed-on line; only the sheet is printed.">
        <PrintableTable
          id="docSampleReport"
          printButtonId="btnPrintSampleReport"
          title="Sample Report"
          letterhead={['Saint Example Parish', '1 Church Street, Springfield']}
          subtitle={['Date From 01/11/2026 To 30/11/2026']}
          columns={[{ key: 'name', header: 'Name', cell: (row: { id: string; name: string; total: string }) => row.name }, { key: 'total', header: 'Total', align: 'end', cell: (row) => row.total }]}
          rows={[{ id: 'a', name: 'Example Family', total: '4' }, { id: 'b', name: 'Sample Family', total: '2' }]}
          getRowKey={(row) => row.id}
          footer="Printed On 15 Nov 2026 10:30 By Jane Example"
        />
      </PrimaryCard>
      <PrimaryCard title="Label Sheet" description="Address labels on Avery 5160 sheets (30 labels of 2.625 x 1 in per Letter page); only the sheets are printed.">
        <LabelSheet
          id="docSampleLabels"
          printButtonId="btnPrintSampleLabels"
          title="Sample Labels"
          labels={[
            { key: 'a', lines: ['To the Example Family', '1 Church Street', 'Springfield, Illinois 62701'] },
            { key: 'b', lines: ['Jane Example', '2 Church Street', 'Springfield, Illinois 62701'] },
            { key: 'c', lines: ['Sample'] },
          ]}
        />
      </PrimaryCard>
    </Stack>
  )
}

function FormsTab() {
  const [language, setLanguage] = useState<string | null>('English')
  const [languages, setLanguages] = useState<string[]>(['English', 'Spanish'])
  const [services, setServices] = useState<string[]>(['Daily Mass'])
  const [contact, setContact] = useState<string | null>('email')
  const [enabled, setEnabled] = useState(true)
  const [view, setView] = useState<'month' | 'week'>('month')
  const [tags, setTags] = useState<string[]>(['historic'])
  const [range, setRange] = useState<DateRange>({ from: '', to: '' })
  const [files, setFiles] = useState<File[]>([])
  const [bio, setBio] = useState('')
  const [richText, setRichText] = useState('<p>Welcome to the <strong>parish</strong>. Mass is at <em>nine</em>.</p>')

  return (
    <Stack gap={6}>
      <PrimaryCard title="Text Inputs" description="Native inputs forward register() props, so they work with react-hook-form directly.">
        <Grid cols={3}>
          <TextField label="Name" placeholder="Full name" hint="As on the register" />
          <TextField label="Email" type="email" startIcon={<Icon as={Mail} />} />
          <TextField label="Password" type="password" />
          <TextField label="Search" type="search" startIcon={<Icon as={Search} />} />
          <TextField label="Date" type="date" />
          <TextField label="Invalid" error="This value is not valid" defaultValue="abc" />
          <TextField label="Disabled" disabled defaultValue="Read only" />
          <TextField label="Amount" type="number" endAdornment="USD" />
        </Grid>
      </PrimaryCard>
      <PrimaryCard title="Selection Controls">
        <Grid cols={3}>
          <Select label="Language (Searchable)" options={options(LANGUAGES)} value={language} onChange={setLanguage} />
          <MultiSelect label="Languages (Multiple)" options={options(LANGUAGES)} value={languages} onChange={setLanguages} />
          <NativeSelect label="Native Select" placeholder="Choose..." options={[{ value: 'a', label: 'Option A' }, { value: 'b', label: 'Option B' }]} />
          <NativeSelect label="Grouped Native Select" placeholder="Choose..." options={[{ value: 'f', label: 'Family A', group: 'Family Groups' }, { value: 'g', label: 'Friends B', group: 'Friends Groups' }]} />
          <CheckboxGroup legend="Services" options={options(['Daily Mass', 'Confession', 'Baptism'])} value={services} onChange={setServices} />
          <RadioGroup name="contact" legend="Preferred Contact" options={[{ value: 'email', label: 'Email' }, { value: 'phone', label: 'Phone' }]} value={contact} onChange={setContact} />
          <Stack gap={4}>
            <Switch label="Weekly Newsletter" description="Sent on Fridays" checked={enabled} onChange={setEnabled} />
            <Checkbox label="I Agree To The Terms" />
            <SegmentedControl label="View" options={[{ value: 'month', label: 'Month' }, { value: 'week', label: 'Week' }]} value={view} onChange={setView} />
          </Stack>
        </Grid>
      </PrimaryCard>
      <PrimaryCard title="Rich Inputs">
        <Grid cols={2}>
          <TagInput label="Tags" value={tags} onChange={setTags} />
          <DateRangeField label="Mass Schedule Period" value={range} onChange={setRange} />
          <TextareaField label="Bio" value={bio} onChange={(e) => { setBio(e.target.value) }} maxLength={200} showCount />
          <FileUpload label="Attachments" multiple value={files} onChange={setFiles} onReject={(m) => { notify.error('Components', m) }} />
        </Grid>
      </PrimaryCard>
      <PrimaryCard title="Rich Text">
        <Grid cols={2}>
          <RichTextEditor label="Announcement" placeholder="Enter announcement" value={richText} onChange={setRichText} />
          <RichTextView value={richText} />
        </Grid>
      </PrimaryCard>
    </Stack>
  )
}

function TablesTab() {
  const [selected, setSelected] = useState<DemoRow[]>([])
  const columns = useMemo<ColumnDef<DemoRow>[]>(() => [
    { accessorKey: 'name', header: 'Name' },
    { accessorKey: 'city', header: 'City' },
    { accessorKey: 'members', header: 'Members', meta: { align: 'right' }, cell: ({ getValue }) => getValue<number>().toLocaleString() },
    { accessorKey: 'status', header: 'Status', cell: ({ row }) => <Badge tone={DEMO_TONE[row.original.status]} dot>{row.original.status}</Badge> },
    { accessorKey: 'contact', header: 'Contact' },
    actionsColumn<DemoRow>(() => [{ key: 'ping', label: 'Send Message', icon: <Icon as={Mail} />, onSelect: () => { notify.info('Components', API_MESSAGES.dataRetrieved) } }]),
  ], [])
  return (
    <Stack gap={4}>
      <Text tone="muted">Client mode: sorting, search, paging, column menu, row selection and CSV export over a full list.</Text>
      <DataTable
        columns={columns}
        data={DEMO_ROWS}
        getRowId={(r) => r.id}
        selectable
        onSelectionChange={setSelected}
        exportFileName="records-demo"
        initialPageSize={10}
        bulkActions={(rows) => <Button size="sm" variant="danger" startIcon={<Icon as={Trash2} />} onClick={() => { notify.warning('Components', API_MESSAGES.deleted) }}>Delete {rows.length}</Button>}
      />
      <Text size="xs" tone="subtle">{selected.length} row(s) selected</Text>
    </Stack>
  )
}

function OverlaysTab() {
  const modal = useDisclosure()
  const drawer = useDisclosure()
  const confirm = useDisclosure()
  return (
    <PrimaryCard title="Modal, Drawer, Confirm And Menu">
      <Row wrap>
        <Button onClick={modal.onOpen}>Open Modal</Button>
        <Button variant="outline" onClick={drawer.onOpen}>Open Drawer</Button>
        <Button variant="danger" onClick={confirm.onOpen}>Confirm Dialog</Button>
        <MenuDropdown
          align="left"
          items={[{ key: 'a', label: 'Rename', onSelect: () => { notify.info('Components', API_MESSAGES.updated) } }, { key: 'b', label: 'Delete', tone: 'danger', onSelect: () => { notify.warning('Components', API_MESSAGES.deleted) } }]}
          render={(props) => <Button variant="outline" {...props}>Menu</Button>}
        />
      </Row>
      <Modal open={modal.open} onClose={modal.onClose} title="Add A Note" description="Notes are visible to your diocese." footer={<><Button variant="outline" onClick={modal.onClose}>Cancel</Button><Button onClick={modal.onClose}>Save</Button></>}>
        <TextareaField label="Note" rows={5} />
      </Modal>
      <Modal open={drawer.open} onClose={drawer.onClose} title="Filters" placement="right" footer={<Button onClick={drawer.onClose}>Apply</Button>}>
        <Stack gap={4}><Select label="Diocese" options={options(['Springfield', 'Riverton'])} value={null} onChange={() => undefined} /><Switch label="Active Only" checked onChange={() => undefined} /></Stack>
      </Modal>
      <ConfirmDialog open={confirm.open} title="Delete Record" message="This cannot be undone." confirmLabel="Delete" tone="danger" onConfirm={confirm.onClose} onCancel={confirm.onClose} />
    </PrimaryCard>
  )
}

export default function ComponentsPage() {
  const [tab, setTab] = useState<TabKey>('basics')
  return (
    <Stack gap={6}>
      <PageHeader title='Components' description="Every shared component with its variants. Pages compose these; they never style raw HTML." />
      <Tabs items={TABS} value={tab} onChange={setTab} />
      {tab === 'basics' && <BasicsTab />}
      {tab === 'forms' && <FormsTab />}
      {tab === 'tables' && <TablesTab />}
      {tab === 'overlays' && <OverlaysTab />}
    </Stack>
  )
}
