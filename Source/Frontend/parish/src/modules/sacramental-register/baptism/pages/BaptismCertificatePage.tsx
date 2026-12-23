import { ArrowLeft } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Alert, Button, Icon, PageSpinner, PrintableDocument } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { toImageDataUrl } from '@app/utilities/imageData'
import { useBaptismCertificate } from '../hooks/useBaptisms'
import { baptismIdFromState, certificateLetterhead, fullName, genderText, issuedText, registerReference } from '../utils/baptismUtils'

const PAGE_TITLE = 'Baptism Certificate'

/**
 * The baptism certificate (`/baptism-certificate`, the id in `location.state`; legacy "View Certificate", an RDLC PDF): the parish letterhead with its logo,
 * the entry and the signature line of the parish priest, printed by the browser (decision P29). Nothing is stored; the API reads the entry with the scope of
 * the register, so a parishioner prints the own family's certificates only.
 */
export default function BaptismCertificatePage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const id = baptismIdFromState(location.state)
  const certificate = useBaptismCertificate(id)
  //#endregion

  //#region Render
  if (id === undefined) return <Navigate to="/baptism" replace />
  if (certificate.isLoading) return <PageSpinner />
  if (certificate.error || !certificate.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(certificate.error)}</Alert>

  const { entry, parish, issuedOn } = certificate.data

  return (
    <PrintableDocument
      id="docBaptismCertificate"
      printButtonId="btnPrintCertificate"
      actions={<Button id="btnBackToBaptisms" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate('/baptism') }}>Back</Button>}
      title="Certificate Of Baptism"
      letterhead={certificateLetterhead(certificate.data)}
      logoSrc={toImageDataUrl(parish.logo, parish.logoContentType)}
      logoAlt={parish.parishName}
      intro="This is to certify that, according to the baptism register of this parish, the person named below was baptised."
      fields={[
        { id: 'txtCertificateName', label: 'Name', value: fullName(entry) },
        { id: 'txtCertificateBaptismName', label: 'Baptism Name', value: entry.baptismName },
        { id: 'txtCertificateGender', label: 'Gender', value: genderText(entry.gender) },
        { id: 'txtCertificateDateOfBirth', label: 'Date Of Birth', value: entry.dateOfBirth ? formatDate(entry.dateOfBirth) : undefined },
        { id: 'txtCertificatePlaceOfBirth', label: 'Place Of Birth', value: entry.placeOfBirth },
        { id: 'txtCertificateFather', label: 'Father Name', value: entry.fatherName },
        { id: 'txtCertificateMother', label: 'Mother Name', value: entry.motherName },
        { id: 'txtCertificateBaptismDate', label: 'Date Of Baptism', value: formatDate(entry.baptismDate) },
        { id: 'txtCertificatePlace', label: 'Place Of Baptism', value: entry.place },
        { id: 'txtCertificateMinister', label: 'Minister', value: entry.ministerName },
        { id: 'txtCertificateGodfather', label: 'God Father', value: entry.godfatherName },
        { id: 'txtCertificateGodmother', label: 'God Mother', value: entry.godmotherName },
        { id: 'txtCertificateCode', label: 'Baptism Code', value: entry.code },
        { id: 'txtCertificateRegister', label: 'Register', value: registerReference(entry) },
      ]}
      notes={entry.notations}
      notesLabel="Notations"
      issued={issuedText(issuedOn)}
      signatures={[{ id: 'txtSignaturePastor', label: 'Parish Priest', name: parish.pastorName ?? undefined, imageSrc: toImageDataUrl(parish.pastorSignature, parish.pastorSignatureContentType), imageAlt: 'Parish Priest Signature' }, { id: 'txtSignatureSeal', label: 'Parish Seal' }]}
    />
  )
  //#endregion
}
