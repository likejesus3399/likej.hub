HTTP/1.1 200 OK
Content-Type: text/xml; charset=utf-8

<?
echo "\<\?xml version='1.0' encoding='utf-8'\?\>";
include "/htdocs/phplib/trace.php";
include "/htdocs/phplib/xnode.php";
include "/htdocs/webinc/config.php";

/* Hidden legacy mode setter only changed /device/layout and left an incomplete,
   unbootable state. Mode conversion is handled by LikeJ's full workflow. */
$result = "ERROR_USE_LIKEJ_MODE_SWITCH";

fwrite("w",$ShellPath, "#!/bin/sh\n");
fwrite("a",$ShellPath, "echo \"[$0]-->Operation mode change rejected; use LikeJ mode switch\" > /dev/console\n");
?>
<soap:Envelope xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xmlns:xsd="http://www.w3.org/2001/XMLSchema" xmlns:soap="http://schemas.xmlsoap.org/soap/envelope/">
	<soap:Body>
		<SetOperationModeResponse xmlns="http://purenetworks.com/HNAP1/">
			<SetOperationModeResult><? echo $result; ?></SetOperationModeResult>
		</SetOperationModeResponse>
	</soap:Body>
</soap:Envelope>
