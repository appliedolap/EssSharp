# EssSharp.Api.FilesApi

All URIs are relative to */essbase/rest/v1*

| Method | HTTP request | Description |
|--------|--------------|-------------|
| [**FilesAbortUpload**](FilesApi.md#filesabortupload) | **DELETE** /files/abort/{path} | Abort Multipart File Upload |
| [**FilesAddFile**](FilesApi.md#filesaddfile) | **PUT** /files/{path} | Upload File or Create Folder |
| [**FilesCopyResource**](FilesApi.md#filescopyresource) | **POST** /files/actions/copy | Copy File |
| [**FilesCreateUpload**](FilesApi.md#filescreateupload) | **POST** /files/upload-create/{path} | Create Multipart File Upload |
| [**FilesDeleteFile**](FilesApi.md#filesdeletefile) | **DELETE** /files/{path} | Delete File or Folder |
| [**FilesExtract**](FilesApi.md#filesextract) | **POST** /files/actions/extract | Extract Zip File |
| [**FilesExtractJob**](FilesApi.md#filesextractjob) | **POST** /files/actions/extractJob | Extract Zip File Using a Job |
| [**FilesGetDatabasesFromLCMZip**](FilesApi.md#filesgetdatabasesfromlcmzip) | **GET** /files/getDatabasesFromLCMZip | Get database names from LCM zip file |
| [**FilesGetSharedPath**](FilesApi.md#filesgetsharedpath) | **GET** /files/sharedpath | Get Shared Path |
| [**FilesGetUserHomePath**](FilesApi.md#filesgetuserhomepath) | **GET** /files/homepath | Get Home Path |
| [**FilesListFiles**](FilesApi.md#fileslistfiles) | **GET** /files/{path} | List or Download Files |
| [**FilesListRootFolders**](FilesApi.md#fileslistrootfolders) | **GET** /files | List Root Folders |
| [**FilesMoveResource**](FilesApi.md#filesmoveresource) | **POST** /files/actions/move | Move or Rename File |
| [**FilesUploadCommit**](FilesApi.md#filesuploadcommit) | **POST** /files/upload-commit/{path} | Commit Multipart File Upload |
| [**FilesUploadPart**](FilesApi.md#filesuploadpart) | **PUT** /files/upload-part/{path} | Upload File Part |
| [**GetObjectStoreURI**](FilesApi.md#getobjectstoreuri) | **GET** /files/getobjectstoreuri |  |
| [**GetUploadConfig**](FilesApi.md#getuploadconfig) | **GET** /files/uploadconfig |  |

<a id="filesabortupload"></a>
# **FilesAbortUpload**
> void FilesAbortUpload (string path, string uploadId)

Abort Multipart File Upload

<p>Terminate the multipart upload operation of a file and delete all the uploaded parts.</p>

### Example
```csharp
using System.Collections.Generic;
using System.Diagnostics;
using EssSharp.Api;
using EssSharp.Client;
using EssSharp.Model;

namespace Example
{
    public class FilesAbortUploadExample
    {
        public static void Main()
        {
            Configuration config = new Configuration();
            config.BasePath = "/essbase/rest/v1";
            // Configure OAuth2 access token for authorization: OAuth2
            config.AccessToken = "YOUR_ACCESS_TOKEN";
            // Configure HTTP basic authorization: basicAuth
            config.Username = "YOUR_USERNAME";
            config.Password = "YOUR_PASSWORD";

            var apiInstance = new FilesApi(config);
            var path = "path_example";  // string | <p>Catalog path of the folder for which to terminate the multipart upload.</p>
            var uploadId = "uploadId_example";  // string | <p>Upload ID of partial file upload initiation.</p>

            try
            {
                // Abort Multipart File Upload
                apiInstance.FilesAbortUpload(path, uploadId);
            }
            catch (ApiException  e)
            {
                Debug.Print("Exception when calling FilesApi.FilesAbortUpload: " + e.Message);
                Debug.Print("Status Code: " + e.ErrorCode);
                Debug.Print(e.StackTrace);
            }
        }
    }
}
```

#### Using the FilesAbortUploadWithHttpInfo variant
This returns an ApiResponse object which contains the response data, status code and headers.

```csharp
try
{
    // Abort Multipart File Upload
    apiInstance.FilesAbortUploadWithHttpInfo(path, uploadId);
}
catch (ApiException e)
{
    Debug.Print("Exception when calling FilesApi.FilesAbortUploadWithHttpInfo: " + e.Message);
    Debug.Print("Status Code: " + e.ErrorCode);
    Debug.Print(e.StackTrace);
}
```

### Parameters

| Name | Type | Description | Notes |
|------|------|-------------|-------|
| **path** | **string** | &lt;p&gt;Catalog path of the folder for which to terminate the multipart upload.&lt;/p&gt; |  |
| **uploadId** | **string** | &lt;p&gt;Upload ID of partial file upload initiation.&lt;/p&gt; |  |

### Return type

void (empty response body)

### Authorization

[OAuth2](../README.md#OAuth2), [basicAuth](../README.md#basicAuth)

### HTTP request headers

 - **Content-Type**: Not defined
 - **Accept**: Not defined


### HTTP response details
| Status code | Description | Response headers |
|-------------|-------------|------------------|
| **204** | &lt;p&gt;&lt;strong&gt;No Content&lt;/strong&gt;&lt;/p&gt;&lt;p&gt;The file upload operation was terminated successfully.&lt;/p&gt; |  -  |
| **500** | &lt;p&gt;Internal Server Error.&lt;/p&gt; |  -  |

[[Back to top]](#) [[Back to API list]](../README.md#documentation-for-api-endpoints) [[Back to Model list]](../README.md#documentation-for-models) [[Back to README]](../README.md)

<a id="filesaddfile"></a>
# **FilesAddFile**
> FilesAddFile200Response FilesAddFile (string path, bool overwrite, System.IO.Stream stream, bool? append = null)

Upload File or Create Folder

<p>Uploads a file to Essbase.</p><p>Supported file types include text files, rules files, calculation script files, and MaxL script files.</p> <p>If there is no content type, and a folder name is specified in the URL, a folder is created.</p>

### Example
```csharp
using System.Collections.Generic;
using System.Diagnostics;
using EssSharp.Api;
using EssSharp.Client;
using EssSharp.Model;

namespace Example
{
    public class FilesAddFileExample
    {
        public static void Main()
        {
            Configuration config = new Configuration();
            config.BasePath = "/essbase/rest/v1";
            // Configure OAuth2 access token for authorization: OAuth2
            config.AccessToken = "YOUR_ACCESS_TOKEN";
            // Configure HTTP basic authorization: basicAuth
            config.Username = "YOUR_USERNAME";
            config.Password = "YOUR_PASSWORD";

            var apiInstance = new FilesApi(config);
            var path = "path_example";  // string | <p>Catalog path. If <code>Content-Type=application/octet-stream</code>, this is a file name. Otherwise, it is a folder name.</p>
            var overwrite = false;  // bool | <p>Applicable only for adding a file. Overwriting folders is not supported.</p> (default to false)
            var stream = new System.IO.MemoryStream(System.IO.File.ReadAllBytes("/path/to/file.txt"));  // System.IO.Stream | Applicable only for adding a file. Provides the stream to upload.
            var append = false;  // bool? | <p>Append to existing file?</p> (optional)  (default to false)

            try
            {
                // Upload File or Create Folder
                FilesAddFile200Response result = apiInstance.FilesAddFile(path, overwrite, stream, append);
                Debug.WriteLine(result);
            }
            catch (ApiException  e)
            {
                Debug.Print("Exception when calling FilesApi.FilesAddFile: " + e.Message);
                Debug.Print("Status Code: " + e.ErrorCode);
                Debug.Print(e.StackTrace);
            }
        }
    }
}
```

#### Using the FilesAddFileWithHttpInfo variant
This returns an ApiResponse object which contains the response data, status code and headers.

```csharp
try
{
    // Upload File or Create Folder
    ApiResponse<FilesAddFile200Response> response = apiInstance.FilesAddFileWithHttpInfo(path, overwrite, stream, append);
    Debug.Write("Status Code: " + response.StatusCode);
    Debug.Write("Response Headers: " + response.Headers);
    Debug.Write("Response Body: " + response.Data);
}
catch (ApiException e)
{
    Debug.Print("Exception when calling FilesApi.FilesAddFileWithHttpInfo: " + e.Message);
    Debug.Print("Status Code: " + e.ErrorCode);
    Debug.Print(e.StackTrace);
}
```

### Parameters

| Name | Type | Description | Notes |
|------|------|-------------|-------|
| **path** | **string** | &lt;p&gt;Catalog path. If &lt;code&gt;Content-Type&#x3D;application/octet-stream&lt;/code&gt;, this is a file name. Otherwise, it is a folder name.&lt;/p&gt; |  |
| **overwrite** | **bool** | &lt;p&gt;Applicable only for adding a file. Overwriting folders is not supported.&lt;/p&gt; | [default to false] |
| **stream** | **System.IO.Stream****System.IO.Stream** | Applicable only for adding a file. Provides the stream to upload. |  |
| **append** | **bool?** | &lt;p&gt;Append to existing file?&lt;/p&gt; | [optional] [default to false] |

### Return type

[**FilesAddFile200Response**](FilesAddFile200Response.md)

### Authorization

[OAuth2](../README.md#OAuth2), [basicAuth](../README.md#basicAuth)

### HTTP request headers

 - **Content-Type**: application/octet-stream
 - **Accept**: application/json, application/xml


### HTTP response details
| Status code | Description | Response headers |
|-------------|-------------|------------------|
| **200** | &lt;p&gt;&lt;strong&gt;OK&lt;/strong&gt;&lt;/p&gt;&lt;p&gt;The file uploaded successfully (if Content-Type is &lt;code&gt;application/octet-stream&lt;/code&gt;), or the folder was created successfully (if there is no Content-Type). |  -  |
| **400** | &lt;p&gt;&lt;strong&gt;Bad Request&lt;/strong&gt;&lt;/p&gt;&lt;p&gt;Logged in user may not have appropriate permissions, or the file or folder may already exist.&lt;/p&gt; |  -  |
| **500** | &lt;p&gt;Internal Server Error.&lt;/p&gt; |  -  |

[[Back to top]](#) [[Back to API list]](../README.md#documentation-for-api-endpoints) [[Back to Model list]](../README.md#documentation-for-models) [[Back to README]](../README.md)

<a id="filescopyresource"></a>
# **FilesCopyResource**
> void FilesCopyResource (FilePathDetail body, bool? overwrite = null)

Copy File

<p>Copy a file from source to destination.</p>

### Example
```csharp
using System.Collections.Generic;
using System.Diagnostics;
using EssSharp.Api;
using EssSharp.Client;
using EssSharp.Model;

namespace Example
{
    public class FilesCopyResourceExample
    {
        public static void Main()
        {
            Configuration config = new Configuration();
            config.BasePath = "/essbase/rest/v1";
            // Configure OAuth2 access token for authorization: OAuth2
            config.AccessToken = "YOUR_ACCESS_TOKEN";
            // Configure HTTP basic authorization: basicAuth
            config.Username = "YOUR_USERNAME";
            config.Password = "YOUR_PASSWORD";

            var apiInstance = new FilesApi(config);
            var body = new FilePathDetail(); // FilePathDetail | <p>File path details.</p>
            var overwrite = false;  // bool? | <p>Overwrite existing file.</p> (optional)  (default to false)

            try
            {
                // Copy File
                apiInstance.FilesCopyResource(body, overwrite);
            }
            catch (ApiException  e)
            {
                Debug.Print("Exception when calling FilesApi.FilesCopyResource: " + e.Message);
                Debug.Print("Status Code: " + e.ErrorCode);
                Debug.Print(e.StackTrace);
            }
        }
    }
}
```

#### Using the FilesCopyResourceWithHttpInfo variant
This returns an ApiResponse object which contains the response data, status code and headers.

```csharp
try
{
    // Copy File
    apiInstance.FilesCopyResourceWithHttpInfo(body, overwrite);
}
catch (ApiException e)
{
    Debug.Print("Exception when calling FilesApi.FilesCopyResourceWithHttpInfo: " + e.Message);
    Debug.Print("Status Code: " + e.ErrorCode);
    Debug.Print(e.StackTrace);
}
```

### Parameters

| Name | Type | Description | Notes |
|------|------|-------------|-------|
| **body** | [**FilePathDetail**](FilePathDetail.md) | &lt;p&gt;File path details.&lt;/p&gt; |  |
| **overwrite** | **bool?** | &lt;p&gt;Overwrite existing file.&lt;/p&gt; | [optional] [default to false] |

### Return type

void (empty response body)

### Authorization

[OAuth2](../README.md#OAuth2), [basicAuth](../README.md#basicAuth)

### HTTP request headers

 - **Content-Type**: application/json, application/xml
 - **Accept**: Not defined


### HTTP response details
| Status code | Description | Response headers |
|-------------|-------------|------------------|
| **200** | &lt;p&gt;&lt;strong&gt;OK&lt;/strong&gt;&lt;/p&gt;&lt;p&gt;File copied successfully.&lt;/p&gt; |  -  |
| **400** | &lt;p&gt;&lt;strong&gt;Bad Request&lt;/strong&gt;&lt;/p&gt;&lt;p&gt;Logged in user may not have appropriate permissions.&lt;/p&gt; |  -  |
| **500** | &lt;p&gt;Internal Server Error.&lt;/p&gt; |  -  |

[[Back to top]](#) [[Back to API list]](../README.md#documentation-for-api-endpoints) [[Back to Model list]](../README.md#documentation-for-models) [[Back to README]](../README.md)

<a id="filescreateupload"></a>
# **FilesCreateUpload**
> CreateFilePartUploadResponse FilesCreateUpload (string path, bool overwrite, bool append, Object body)

Create Multipart File Upload

<p>Initialize a file upload in parts. This operation registers the file object and returns a unique upload ID, which must be included in any request related to this file-part upload.</p><p>Multipart file upload can improve performance of uploads by parallelizing them into threads. Multipart upload also protects against needing to restart large uploads in case of network failures.</p><p>This operation is the first step in the multi-part file upload process. The next steps are to upload the file parts, and then commit the upload.</p><p><b>See Also</b></p><ul><li><a href=\"./op-files-upload-part-path-put.html\">Upload File Part</a></li><li><a href=\"./op-files-upload-commit-path-post.html\">Commit Partial File Upload</a></li><li><a href=\"./op-files-abort-path-delete.html\">Abort Multipart File Upload</a></li></ul>

### Example
```csharp
using System.Collections.Generic;
using System.Diagnostics;
using EssSharp.Api;
using EssSharp.Client;
using EssSharp.Model;

namespace Example
{
    public class FilesCreateUploadExample
    {
        public static void Main()
        {
            Configuration config = new Configuration();
            config.BasePath = "/essbase/rest/v1";
            // Configure OAuth2 access token for authorization: OAuth2
            config.AccessToken = "YOUR_ACCESS_TOKEN";
            // Configure HTTP basic authorization: basicAuth
            config.Username = "YOUR_USERNAME";
            config.Password = "YOUR_PASSWORD";

            var apiInstance = new FilesApi(config);
            var path = "path_example";  // string | <p>Catalog path of the folder to which you want to upload the file.</p>
            var overwrite = false;  // bool | <p>Overwrite if file exists?</p> (default to false)
            var append = false;  // bool | <p>Append to an existing file?</p> (default to false)
            var body = null;  // Object | An empty object.

            try
            {
                // Create Multipart File Upload
                CreateFilePartUploadResponse result = apiInstance.FilesCreateUpload(path, overwrite, append, body);
                Debug.WriteLine(result);
            }
            catch (ApiException  e)
            {
                Debug.Print("Exception when calling FilesApi.FilesCreateUpload: " + e.Message);
                Debug.Print("Status Code: " + e.ErrorCode);
                Debug.Print(e.StackTrace);
            }
        }
    }
}
```

#### Using the FilesCreateUploadWithHttpInfo variant
This returns an ApiResponse object which contains the response data, status code and headers.

```csharp
try
{
    // Create Multipart File Upload
    ApiResponse<CreateFilePartUploadResponse> response = apiInstance.FilesCreateUploadWithHttpInfo(path, overwrite, append, body);
    Debug.Write("Status Code: " + response.StatusCode);
    Debug.Write("Response Headers: " + response.Headers);
    Debug.Write("Response Body: " + response.Data);
}
catch (ApiException e)
{
    Debug.Print("Exception when calling FilesApi.FilesCreateUploadWithHttpInfo: " + e.Message);
    Debug.Print("Status Code: " + e.ErrorCode);
    Debug.Print(e.StackTrace);
}
```

### Parameters

| Name | Type | Description | Notes |
|------|------|-------------|-------|
| **path** | **string** | &lt;p&gt;Catalog path of the folder to which you want to upload the file.&lt;/p&gt; |  |
| **overwrite** | **bool** | &lt;p&gt;Overwrite if file exists?&lt;/p&gt; | [default to false] |
| **append** | **bool** | &lt;p&gt;Append to an existing file?&lt;/p&gt; | [default to false] |
| **body** | **Object** | An empty object. |  |

### Return type

[**CreateFilePartUploadResponse**](CreateFilePartUploadResponse.md)

### Authorization

[OAuth2](../README.md#OAuth2), [basicAuth](../README.md#basicAuth)

### HTTP request headers

 - **Content-Type**: application/json
 - **Accept**: application/json, application/xml


### HTTP response details
| Status code | Description | Response headers |
|-------------|-------------|------------------|
| **200** | &lt;p&gt;&lt;strong&gt;OK&lt;/strong&gt;&lt;/p&gt;&lt;p&gt;File registered successfully. Returns unique ID.&lt;/p&gt; |  -  |
| **400** | &lt;p&gt;&lt;strong&gt;Bad Request&lt;/strong&gt;&lt;/p&gt;&lt;p&gt;Logged in user may not have appropriate permissions, or the file may already exist.&lt;/p&gt; |  -  |
| **500** | &lt;p&gt;Internal Server Error.&lt;/p&gt; |  -  |

[[Back to top]](#) [[Back to API list]](../README.md#documentation-for-api-endpoints) [[Back to Model list]](../README.md#documentation-for-models) [[Back to README]](../README.md)

<a id="filesdeletefile"></a>
# **FilesDeleteFile**
> void FilesDeleteFile (string path)

Delete File or Folder

<p>Delete the file or folder specified in the path.</p>

### Example
```csharp
using System.Collections.Generic;
using System.Diagnostics;
using EssSharp.Api;
using EssSharp.Client;
using EssSharp.Model;

namespace Example
{
    public class FilesDeleteFileExample
    {
        public static void Main()
        {
            Configuration config = new Configuration();
            config.BasePath = "/essbase/rest/v1";
            // Configure OAuth2 access token for authorization: OAuth2
            config.AccessToken = "YOUR_ACCESS_TOKEN";
            // Configure HTTP basic authorization: basicAuth
            config.Username = "YOUR_USERNAME";
            config.Password = "YOUR_PASSWORD";

            var apiInstance = new FilesApi(config);
            var path = "path_example";  // string | Path of file/folder to delete

            try
            {
                // Delete File or Folder
                apiInstance.FilesDeleteFile(path);
            }
            catch (ApiException  e)
            {
                Debug.Print("Exception when calling FilesApi.FilesDeleteFile: " + e.Message);
                Debug.Print("Status Code: " + e.ErrorCode);
                Debug.Print(e.StackTrace);
            }
        }
    }
}
```

#### Using the FilesDeleteFileWithHttpInfo variant
This returns an ApiResponse object which contains the response data, status code and headers.

```csharp
try
{
    // Delete File or Folder
    apiInstance.FilesDeleteFileWithHttpInfo(path);
}
catch (ApiException e)
{
    Debug.Print("Exception when calling FilesApi.FilesDeleteFileWithHttpInfo: " + e.Message);
    Debug.Print("Status Code: " + e.ErrorCode);
    Debug.Print(e.StackTrace);
}
```

### Parameters

| Name | Type | Description | Notes |
|------|------|-------------|-------|
| **path** | **string** | Path of file/folder to delete |  |

### Return type

void (empty response body)

### Authorization

[OAuth2](../README.md#OAuth2), [basicAuth](../README.md#basicAuth)

### HTTP request headers

 - **Content-Type**: Not defined
 - **Accept**: Not defined


### HTTP response details
| Status code | Description | Response headers |
|-------------|-------------|------------------|
| **204** | &lt;p&gt;&lt;strong&gt;No Content&lt;/strong&gt;&lt;/p&gt;&lt;p&gt;The file or folder was removed successfully.&lt;/p&gt; |  -  |
| **400** | &lt;p&gt;&lt;strong&gt;Bad Request&lt;/strong&gt;&lt;/p&gt;&lt;p&gt;Logged in user may not have appropriate permissions.&lt;/p&gt; |  -  |
| **500** | &lt;p&gt;Internal Server Error.&lt;/p&gt; |  -  |

[[Back to top]](#) [[Back to API list]](../README.md#documentation-for-api-endpoints) [[Back to Model list]](../README.md#documentation-for-models) [[Back to README]](../README.md)

<a id="filesextract"></a>
# **FilesExtract**
> void FilesExtract (ZipFileDetails body, bool? overwrite = null)

Extract Zip File

<p>Extract a zip file on same location. Supported for applications, users and shared folders.</p>

### Example
```csharp
using System.Collections.Generic;
using System.Diagnostics;
using EssSharp.Api;
using EssSharp.Client;
using EssSharp.Model;

namespace Example
{
    public class FilesExtractExample
    {
        public static void Main()
        {
            Configuration config = new Configuration();
            config.BasePath = "/essbase/rest/v1";
            // Configure OAuth2 access token for authorization: OAuth2
            config.AccessToken = "YOUR_ACCESS_TOKEN";
            // Configure HTTP basic authorization: basicAuth
            config.Username = "YOUR_USERNAME";
            config.Password = "YOUR_PASSWORD";

            var apiInstance = new FilesApi(config);
            var body = new ZipFileDetails(); // ZipFileDetails | <p>Zip file path details.</p>
            var overwrite = false;  // bool? | <p>Overwrite existing file. Not applicable for folder.</p> (optional)  (default to false)

            try
            {
                // Extract Zip File
                apiInstance.FilesExtract(body, overwrite);
            }
            catch (ApiException  e)
            {
                Debug.Print("Exception when calling FilesApi.FilesExtract: " + e.Message);
                Debug.Print("Status Code: " + e.ErrorCode);
                Debug.Print(e.StackTrace);
            }
        }
    }
}
```

#### Using the FilesExtractWithHttpInfo variant
This returns an ApiResponse object which contains the response data, status code and headers.

```csharp
try
{
    // Extract Zip File
    apiInstance.FilesExtractWithHttpInfo(body, overwrite);
}
catch (ApiException e)
{
    Debug.Print("Exception when calling FilesApi.FilesExtractWithHttpInfo: " + e.Message);
    Debug.Print("Status Code: " + e.ErrorCode);
    Debug.Print(e.StackTrace);
}
```

### Parameters

| Name | Type | Description | Notes |
|------|------|-------------|-------|
| **body** | [**ZipFileDetails**](ZipFileDetails.md) | &lt;p&gt;Zip file path details.&lt;/p&gt; |  |
| **overwrite** | **bool?** | &lt;p&gt;Overwrite existing file. Not applicable for folder.&lt;/p&gt; | [optional] [default to false] |

### Return type

void (empty response body)

### Authorization

[OAuth2](../README.md#OAuth2), [basicAuth](../README.md#basicAuth)

### HTTP request headers

 - **Content-Type**: application/json, application/xml
 - **Accept**: Not defined


### HTTP response details
| Status code | Description | Response headers |
|-------------|-------------|------------------|
| **200** | &lt;p&gt;&lt;strong&gt;OK&lt;/strong&gt;&lt;/p&gt;&lt;p&gt;The file operation completed successfully.&lt;/p&gt; |  -  |
| **400** | &lt;p&gt;&lt;strong&gt;Bad Request&lt;/strong&gt;&lt;/p&gt;&lt;p&gt;Contains an invalid special character.&lt;/p&gt; |  -  |
| **500** | &lt;p&gt;Internal Server Error.&lt;/p&gt; |  -  |

[[Back to top]](#) [[Back to API list]](../README.md#documentation-for-api-endpoints) [[Back to Model list]](../README.md#documentation-for-models) [[Back to README]](../README.md)

<a id="filesextractjob"></a>
# **FilesExtractJob**
> ExtractJobResponse FilesExtractJob (ZipFileDetails body, bool? overwrite = null)

Extract Zip File Using a Job

<p>Extract a zip file on the current Essbase catalog, using a system job. Supported for applications, users and shared folders.</p><p>This endpoint is similar to <a href=\"./op-files-actions-extract-post.html\">Extract Zip File</a>, except it initiates a system job you can monitor using <a href=\"./op-jobs-get.html\">Get Job List</a>. Use this endpoint if you experience failures with <a href=\"./op-files-actions-extract-post.html\">Extract Zip File</a>.</p>

### Example
```csharp
using System.Collections.Generic;
using System.Diagnostics;
using EssSharp.Api;
using EssSharp.Client;
using EssSharp.Model;

namespace Example
{
    public class FilesExtractJobExample
    {
        public static void Main()
        {
            Configuration config = new Configuration();
            config.BasePath = "/essbase/rest/v1";
            // Configure OAuth2 access token for authorization: OAuth2
            config.AccessToken = "YOUR_ACCESS_TOKEN";
            // Configure HTTP basic authorization: basicAuth
            config.Username = "YOUR_USERNAME";
            config.Password = "YOUR_PASSWORD";

            var apiInstance = new FilesApi(config);
            var body = new ZipFileDetails(); // ZipFileDetails | <p>Zip file path details.</p>
            var overwrite = false;  // bool? | <p>Overwrite existing file. Not applicable for folder.</p> (optional)  (default to false)

            try
            {
                // Extract Zip File Using a Job
                ExtractJobResponse result = apiInstance.FilesExtractJob(body, overwrite);
                Debug.WriteLine(result);
            }
            catch (ApiException  e)
            {
                Debug.Print("Exception when calling FilesApi.FilesExtractJob: " + e.Message);
                Debug.Print("Status Code: " + e.ErrorCode);
                Debug.Print(e.StackTrace);
            }
        }
    }
}
```

#### Using the FilesExtractJobWithHttpInfo variant
This returns an ApiResponse object which contains the response data, status code and headers.

```csharp
try
{
    // Extract Zip File Using a Job
    ApiResponse<ExtractJobResponse> response = apiInstance.FilesExtractJobWithHttpInfo(body, overwrite);
    Debug.Write("Status Code: " + response.StatusCode);
    Debug.Write("Response Headers: " + response.Headers);
    Debug.Write("Response Body: " + response.Data);
}
catch (ApiException e)
{
    Debug.Print("Exception when calling FilesApi.FilesExtractJobWithHttpInfo: " + e.Message);
    Debug.Print("Status Code: " + e.ErrorCode);
    Debug.Print(e.StackTrace);
}
```

### Parameters

| Name | Type | Description | Notes |
|------|------|-------------|-------|
| **body** | [**ZipFileDetails**](ZipFileDetails.md) | &lt;p&gt;Zip file path details.&lt;/p&gt; |  |
| **overwrite** | **bool?** | &lt;p&gt;Overwrite existing file. Not applicable for folder.&lt;/p&gt; | [optional] [default to false] |

### Return type

[**ExtractJobResponse**](ExtractJobResponse.md)

### Authorization

[OAuth2](../README.md#OAuth2), [basicAuth](../README.md#basicAuth)

### HTTP request headers

 - **Content-Type**: application/json, application/xml
 - **Accept**: application/json


### HTTP response details
| Status code | Description | Response headers |
|-------------|-------------|------------------|
| **200** | &lt;p&gt;&lt;strong&gt;OK&lt;/strong&gt;&lt;/p&gt;&lt;p&gt;The zip file extractor job is submitted successfully.&lt;/p&gt; |  -  |
| **400** | &lt;p&gt;&lt;strong&gt;Bad Request&lt;/strong&gt;&lt;/p&gt;&lt;p&gt;The submission of zip file extractor job failed.&lt;/p&gt; |  -  |
| **500** | &lt;p&gt;Internal Server Error.&lt;/p&gt; |  -  |

[[Back to top]](#) [[Back to API list]](../README.md#documentation-for-api-endpoints) [[Back to Model list]](../README.md#documentation-for-models) [[Back to README]](../README.md)

<a id="filesgetdatabasesfromlcmzip"></a>
# **FilesGetDatabasesFromLCMZip**
> List&lt;string&gt; FilesGetDatabasesFromLCMZip (string zipFileName)

Get database names from LCM zip file

Extracts database names from the Databases folder in an LCM zip file

### Example
```csharp
using System.Collections.Generic;
using System.Diagnostics;
using EssSharp.Api;
using EssSharp.Client;
using EssSharp.Model;

namespace Example
{
    public class FilesGetDatabasesFromLCMZipExample
    {
        public static void Main()
        {
            Configuration config = new Configuration();
            config.BasePath = "/essbase/rest/v1";
            // Configure OAuth2 access token for authorization: OAuth2
            config.AccessToken = "YOUR_ACCESS_TOKEN";
            // Configure HTTP basic authorization: basicAuth
            config.Username = "YOUR_USERNAME";
            config.Password = "YOUR_PASSWORD";

            var apiInstance = new FilesApi(config);
            var zipFileName = "zipFileName_example";  // string | Zip file path

            try
            {
                // Get database names from LCM zip file
                List<string> result = apiInstance.FilesGetDatabasesFromLCMZip(zipFileName);
                Debug.WriteLine(result);
            }
            catch (ApiException  e)
            {
                Debug.Print("Exception when calling FilesApi.FilesGetDatabasesFromLCMZip: " + e.Message);
                Debug.Print("Status Code: " + e.ErrorCode);
                Debug.Print(e.StackTrace);
            }
        }
    }
}
```

#### Using the FilesGetDatabasesFromLCMZipWithHttpInfo variant
This returns an ApiResponse object which contains the response data, status code and headers.

```csharp
try
{
    // Get database names from LCM zip file
    ApiResponse<List<string>> response = apiInstance.FilesGetDatabasesFromLCMZipWithHttpInfo(zipFileName);
    Debug.Write("Status Code: " + response.StatusCode);
    Debug.Write("Response Headers: " + response.Headers);
    Debug.Write("Response Body: " + response.Data);
}
catch (ApiException e)
{
    Debug.Print("Exception when calling FilesApi.FilesGetDatabasesFromLCMZipWithHttpInfo: " + e.Message);
    Debug.Print("Status Code: " + e.ErrorCode);
    Debug.Print(e.StackTrace);
}
```

### Parameters

| Name | Type | Description | Notes |
|------|------|-------------|-------|
| **zipFileName** | **string** | Zip file path |  |

### Return type

**List<string>**

### Authorization

[OAuth2](../README.md#OAuth2), [basicAuth](../README.md#basicAuth)

### HTTP request headers

 - **Content-Type**: Not defined
 - **Accept**: application/json, application/xml


### HTTP response details
| Status code | Description | Response headers |
|-------------|-------------|------------------|
| **200** | OK |  -  |
| **400** | Validation Failed |  -  |
| **500** | Internal Server Error |  -  |

[[Back to top]](#) [[Back to API list]](../README.md#documentation-for-api-endpoints) [[Back to Model list]](../README.md#documentation-for-models) [[Back to README]](../README.md)

<a id="filesgetsharedpath"></a>
# **FilesGetSharedPath**
> string FilesGetSharedPath ()

Get Shared Path

<p>Get the shared path in the Essbase file catalog. This directory is a good location to store files and artifacts that you can use in more than one cube. Its contents are accessible to all users.</p>

### Example
```csharp
using System.Collections.Generic;
using System.Diagnostics;
using EssSharp.Api;
using EssSharp.Client;
using EssSharp.Model;

namespace Example
{
    public class FilesGetSharedPathExample
    {
        public static void Main()
        {
            Configuration config = new Configuration();
            config.BasePath = "/essbase/rest/v1";
            // Configure OAuth2 access token for authorization: OAuth2
            config.AccessToken = "YOUR_ACCESS_TOKEN";
            // Configure HTTP basic authorization: basicAuth
            config.Username = "YOUR_USERNAME";
            config.Password = "YOUR_PASSWORD";

            var apiInstance = new FilesApi(config);

            try
            {
                // Get Shared Path
                string result = apiInstance.FilesGetSharedPath();
                Debug.WriteLine(result);
            }
            catch (ApiException  e)
            {
                Debug.Print("Exception when calling FilesApi.FilesGetSharedPath: " + e.Message);
                Debug.Print("Status Code: " + e.ErrorCode);
                Debug.Print(e.StackTrace);
            }
        }
    }
}
```

#### Using the FilesGetSharedPathWithHttpInfo variant
This returns an ApiResponse object which contains the response data, status code and headers.

```csharp
try
{
    // Get Shared Path
    ApiResponse<string> response = apiInstance.FilesGetSharedPathWithHttpInfo();
    Debug.Write("Status Code: " + response.StatusCode);
    Debug.Write("Response Headers: " + response.Headers);
    Debug.Write("Response Body: " + response.Data);
}
catch (ApiException e)
{
    Debug.Print("Exception when calling FilesApi.FilesGetSharedPathWithHttpInfo: " + e.Message);
    Debug.Print("Status Code: " + e.ErrorCode);
    Debug.Print(e.StackTrace);
}
```

### Parameters
This endpoint does not need any parameter.
### Return type

**string**

### Authorization

[OAuth2](../README.md#OAuth2), [basicAuth](../README.md#basicAuth)

### HTTP request headers

 - **Content-Type**: Not defined
 - **Accept**: application/json, application/xml


### HTTP response details
| Status code | Description | Response headers |
|-------------|-------------|------------------|
| **200** | &lt;p&gt;&lt;strong&gt;OK&lt;/strong&gt;&lt;/p&gt;&lt;p&gt;The shared path was returned successfully.&lt;/p&gt; |  -  |
| **400** | &lt;p&gt;&lt;strong&gt;Bad Request&lt;/strong&gt;&lt;/p&gt;&lt;p&gt;Logged in user may not have appropriate permissions.&lt;/p&gt; |  -  |
| **500** | &lt;p&gt;Internal Server Error.&lt;/p&gt; |  -  |

[[Back to top]](#) [[Back to API list]](../README.md#documentation-for-api-endpoints) [[Back to Model list]](../README.md#documentation-for-models) [[Back to README]](../README.md)

<a id="filesgetuserhomepath"></a>
# **FilesGetUserHomePath**
> string FilesGetUserHomePath ()

Get Home Path

<p>Get the home path of the current logged in user.</p>

### Example
```csharp
using System.Collections.Generic;
using System.Diagnostics;
using EssSharp.Api;
using EssSharp.Client;
using EssSharp.Model;

namespace Example
{
    public class FilesGetUserHomePathExample
    {
        public static void Main()
        {
            Configuration config = new Configuration();
            config.BasePath = "/essbase/rest/v1";
            // Configure OAuth2 access token for authorization: OAuth2
            config.AccessToken = "YOUR_ACCESS_TOKEN";
            // Configure HTTP basic authorization: basicAuth
            config.Username = "YOUR_USERNAME";
            config.Password = "YOUR_PASSWORD";

            var apiInstance = new FilesApi(config);

            try
            {
                // Get Home Path
                string result = apiInstance.FilesGetUserHomePath();
                Debug.WriteLine(result);
            }
            catch (ApiException  e)
            {
                Debug.Print("Exception when calling FilesApi.FilesGetUserHomePath: " + e.Message);
                Debug.Print("Status Code: " + e.ErrorCode);
                Debug.Print(e.StackTrace);
            }
        }
    }
}
```

#### Using the FilesGetUserHomePathWithHttpInfo variant
This returns an ApiResponse object which contains the response data, status code and headers.

```csharp
try
{
    // Get Home Path
    ApiResponse<string> response = apiInstance.FilesGetUserHomePathWithHttpInfo();
    Debug.Write("Status Code: " + response.StatusCode);
    Debug.Write("Response Headers: " + response.Headers);
    Debug.Write("Response Body: " + response.Data);
}
catch (ApiException e)
{
    Debug.Print("Exception when calling FilesApi.FilesGetUserHomePathWithHttpInfo: " + e.Message);
    Debug.Print("Status Code: " + e.ErrorCode);
    Debug.Print(e.StackTrace);
}
```

### Parameters
This endpoint does not need any parameter.
### Return type

**string**

### Authorization

[OAuth2](../README.md#OAuth2), [basicAuth](../README.md#basicAuth)

### HTTP request headers

 - **Content-Type**: Not defined
 - **Accept**: application/json, application/xml


### HTTP response details
| Status code | Description | Response headers |
|-------------|-------------|------------------|
| **200** | &lt;p&gt;&lt;strong&gt;OK&lt;/strong&gt;&lt;/p&gt;&lt;p&gt;User home path.&lt;/p&gt; |  -  |
| **400** | &lt;p&gt;&lt;strong&gt;Bad Request&lt;/strong&gt;&lt;/p&gt;&lt;p&gt;Logged in user may not have appropriate permissions.&lt;/p&gt; |  -  |
| **500** | &lt;p&gt;Internal Server Error.&lt;/p&gt; |  -  |

[[Back to top]](#) [[Back to API list]](../README.md#documentation-for-api-endpoints) [[Back to Model list]](../README.md#documentation-for-models) [[Back to README]](../README.md)

<a id="fileslistfiles"></a>
# **FilesListFiles**
> FileCollectionResponse FilesListFiles (string path, int? offset = null, int? limit = null, string type = null, string orderBy = null, bool? overwrite = null, string action = null, long? fileSize = null, string filter = null, bool? recursive = null)

List or Download Files

<p>Returns a list of files, or downloads the specified file. To list files, use <code>Accept='application/json'</code> for the Accept header. To download, use <code>Accept='application/octet-stream'</code> for the Accept header.</p>

### Example
```csharp
using System.Collections.Generic;
using System.Diagnostics;
using EssSharp.Api;
using EssSharp.Client;
using EssSharp.Model;

namespace Example
{
    public class FilesListFilesExample
    {
        public static void Main()
        {
            Configuration config = new Configuration();
            config.BasePath = "/essbase/rest/v1";
            // Configure OAuth2 access token for authorization: OAuth2
            config.AccessToken = "YOUR_ACCESS_TOKEN";
            // Configure HTTP basic authorization: basicAuth
            config.Username = "YOUR_USERNAME";
            config.Password = "YOUR_PASSWORD";

            var apiInstance = new FilesApi(config);
            var path = "path_example";  // string | <p>Catalog path, starting with <code>applications</code>, <code>shared</code>, or <code>users</code>. If listing files, this is the folder path. If downloading files, this is the file path.</p><p>Examples:</p><ul><li><code>applications/sample</code></li><li><code>shared</code></li><li><code>users/ksmith</code></li></ul>
            var offset = 56;  // int? | <p>Number of items to omit from the start of the result set. Default value is 0. Applicable only for listing files.</p> (optional) 
            var limit = 56;  // int? | <p>Maximum number of files to return. Applicable only for listing files.</p> (optional) 
            var type = "type_example";  // string | <p>List files by type. If type is not specified, returns all files. Applicable only for listing files.</p> (optional) 
            var orderBy = "\"\"";  // string | <p>Order By specification in format:<code>column</code>:<code>direction</code>. e.g.<code>name:asc</code> </p> (optional)  (default to "")
            var overwrite = false;  // bool? | <p>If true, overwrite files. If false, any existing file is validated but not overwritten. Applicable only with query parameters  <code>action=validateUpload</code> and <code>Accept='application/json'</code> or <code>Accept='application/xml'</code> . Default value is false.</p> (optional)  (default to false)
            var action = "action_example";  // string | <p>Validates the upload. Supported action values are <code>validateUpload</code> and <code>'Accept=application/json'</code> or <code>'Accept=application/xml'</code>.</p> (optional) 
            var fileSize = 789L;  // long? | <p>Validates whether enough free space is available. Applicable only with query parameters <code>action='validateUpload'</code> and <code>Accept='application/json'</code> or <code>Accept='application/xml'</code>.</p> (optional) 
            var filter = "filter_example";  // string | <p>Filter the list of files.</p> (optional) 
            var recursive = false;  // bool? | <p>Recursive param to get search result as recursive.</p> (optional)  (default to false)

            try
            {
                // List or Download Files
                FileCollectionResponse result = apiInstance.FilesListFiles(path, offset, limit, type, orderBy, overwrite, action, fileSize, filter, recursive);
                Debug.WriteLine(result);
            }
            catch (ApiException  e)
            {
                Debug.Print("Exception when calling FilesApi.FilesListFiles: " + e.Message);
                Debug.Print("Status Code: " + e.ErrorCode);
                Debug.Print(e.StackTrace);
            }
        }
    }
}
```

#### Using the FilesListFilesWithHttpInfo variant
This returns an ApiResponse object which contains the response data, status code and headers.

```csharp
try
{
    // List or Download Files
    ApiResponse<FileCollectionResponse> response = apiInstance.FilesListFilesWithHttpInfo(path, offset, limit, type, orderBy, overwrite, action, fileSize, filter, recursive);
    Debug.Write("Status Code: " + response.StatusCode);
    Debug.Write("Response Headers: " + response.Headers);
    Debug.Write("Response Body: " + response.Data);
}
catch (ApiException e)
{
    Debug.Print("Exception when calling FilesApi.FilesListFilesWithHttpInfo: " + e.Message);
    Debug.Print("Status Code: " + e.ErrorCode);
    Debug.Print(e.StackTrace);
}
```

### Parameters

| Name | Type | Description | Notes |
|------|------|-------------|-------|
| **path** | **string** | &lt;p&gt;Catalog path, starting with &lt;code&gt;applications&lt;/code&gt;, &lt;code&gt;shared&lt;/code&gt;, or &lt;code&gt;users&lt;/code&gt;. If listing files, this is the folder path. If downloading files, this is the file path.&lt;/p&gt;&lt;p&gt;Examples:&lt;/p&gt;&lt;ul&gt;&lt;li&gt;&lt;code&gt;applications/sample&lt;/code&gt;&lt;/li&gt;&lt;li&gt;&lt;code&gt;shared&lt;/code&gt;&lt;/li&gt;&lt;li&gt;&lt;code&gt;users/ksmith&lt;/code&gt;&lt;/li&gt;&lt;/ul&gt; |  |
| **offset** | **int?** | &lt;p&gt;Number of items to omit from the start of the result set. Default value is 0. Applicable only for listing files.&lt;/p&gt; | [optional]  |
| **limit** | **int?** | &lt;p&gt;Maximum number of files to return. Applicable only for listing files.&lt;/p&gt; | [optional]  |
| **type** | **string** | &lt;p&gt;List files by type. If type is not specified, returns all files. Applicable only for listing files.&lt;/p&gt; | [optional]  |
| **orderBy** | **string** | &lt;p&gt;Order By specification in format:&lt;code&gt;column&lt;/code&gt;:&lt;code&gt;direction&lt;/code&gt;. e.g.&lt;code&gt;name:asc&lt;/code&gt; &lt;/p&gt; | [optional] [default to &quot;&quot;] |
| **overwrite** | **bool?** | &lt;p&gt;If true, overwrite files. If false, any existing file is validated but not overwritten. Applicable only with query parameters  &lt;code&gt;action&#x3D;validateUpload&lt;/code&gt; and &lt;code&gt;Accept&#x3D;&#39;application/json&#39;&lt;/code&gt; or &lt;code&gt;Accept&#x3D;&#39;application/xml&#39;&lt;/code&gt; . Default value is false.&lt;/p&gt; | [optional] [default to false] |
| **action** | **string** | &lt;p&gt;Validates the upload. Supported action values are &lt;code&gt;validateUpload&lt;/code&gt; and &lt;code&gt;&#39;Accept&#x3D;application/json&#39;&lt;/code&gt; or &lt;code&gt;&#39;Accept&#x3D;application/xml&#39;&lt;/code&gt;.&lt;/p&gt; | [optional]  |
| **fileSize** | **long?** | &lt;p&gt;Validates whether enough free space is available. Applicable only with query parameters &lt;code&gt;action&#x3D;&#39;validateUpload&#39;&lt;/code&gt; and &lt;code&gt;Accept&#x3D;&#39;application/json&#39;&lt;/code&gt; or &lt;code&gt;Accept&#x3D;&#39;application/xml&#39;&lt;/code&gt;.&lt;/p&gt; | [optional]  |
| **filter** | **string** | &lt;p&gt;Filter the list of files.&lt;/p&gt; | [optional]  |
| **recursive** | **bool?** | &lt;p&gt;Recursive param to get search result as recursive.&lt;/p&gt; | [optional] [default to false] |

### Return type

[**FileCollectionResponse**](FileCollectionResponse.md)

### Authorization

[OAuth2](../README.md#OAuth2), [basicAuth](../README.md#basicAuth)

### HTTP request headers

 - **Content-Type**: Not defined
 - **Accept**: application/json, application/xml


### HTTP response details
| Status code | Description | Response headers |
|-------------|-------------|------------------|
| **200** | &lt;p&gt;&lt;strong&gt;OK&lt;/strong&gt;&lt;/p&gt;&lt;p&gt; Response type can be either JSON/XML or stream, depending on the Accept header. If &lt;code&gt;Accept&#x3D;application/json&lt;/code&gt; or &lt;code&gt;Accept&#x3D;application/xml&lt;/code&gt;, the response lists files and current folder details. If &lt;code&gt;Accept&#x3D;application/octet-stream&lt;/code&gt;, the response is returned as a stream. If query parameters include &lt;code&gt;action&#x3D;validateUpload&lt;/code&gt; and &lt;code&gt;Accept&#x3D;&#39;application/json&#39;&lt;/code&gt; or &lt;code&gt;Accept&#x3D;&#39;application/xml&#39;&lt;/code&gt;, the response is empty.&lt;/p&gt; |  -  |
| **400** | &lt;p&gt;&lt;strong&gt;Bad Request&lt;/strong&gt;&lt;/p&gt;&lt;p&gt;Logged in user may not have appropriate permissions, or the file may already exist when query parameters include &lt;code&gt;action&#x3D;validateUpload&lt;/code&gt; and &lt;code&gt;Accept&#x3D;&#39;application/json&#39;&lt;/code&gt; or &lt;code&gt;Accept&#x3D;&#39;application/xml&#39;&lt;/code&gt;.&lt;/p&gt; |  -  |
| **500** | &lt;p&gt;Internal Server Error.&lt;/p&gt; |  -  |

[[Back to top]](#) [[Back to API list]](../README.md#documentation-for-api-endpoints) [[Back to Model list]](../README.md#documentation-for-models) [[Back to README]](../README.md)

<a id="fileslistrootfolders"></a>
# **FilesListRootFolders**
> FileCollectionResponse FilesListRootFolders (string filter = null, bool? recursive = null)

List Root Folders

<p>List catalog root folders.</p>

### Example
```csharp
using System.Collections.Generic;
using System.Diagnostics;
using EssSharp.Api;
using EssSharp.Client;
using EssSharp.Model;

namespace Example
{
    public class FilesListRootFoldersExample
    {
        public static void Main()
        {
            Configuration config = new Configuration();
            config.BasePath = "/essbase/rest/v1";
            // Configure OAuth2 access token for authorization: OAuth2
            config.AccessToken = "YOUR_ACCESS_TOKEN";
            // Configure HTTP basic authorization: basicAuth
            config.Username = "YOUR_USERNAME";
            config.Password = "YOUR_PASSWORD";

            var apiInstance = new FilesApi(config);
            var filter = "filter_example";  // string | <p>Filter the list of files.</p> (optional) 
            var recursive = false;  // bool? | <p>Return search results recursively.</p> (optional)  (default to false)

            try
            {
                // List Root Folders
                FileCollectionResponse result = apiInstance.FilesListRootFolders(filter, recursive);
                Debug.WriteLine(result);
            }
            catch (ApiException  e)
            {
                Debug.Print("Exception when calling FilesApi.FilesListRootFolders: " + e.Message);
                Debug.Print("Status Code: " + e.ErrorCode);
                Debug.Print(e.StackTrace);
            }
        }
    }
}
```

#### Using the FilesListRootFoldersWithHttpInfo variant
This returns an ApiResponse object which contains the response data, status code and headers.

```csharp
try
{
    // List Root Folders
    ApiResponse<FileCollectionResponse> response = apiInstance.FilesListRootFoldersWithHttpInfo(filter, recursive);
    Debug.Write("Status Code: " + response.StatusCode);
    Debug.Write("Response Headers: " + response.Headers);
    Debug.Write("Response Body: " + response.Data);
}
catch (ApiException e)
{
    Debug.Print("Exception when calling FilesApi.FilesListRootFoldersWithHttpInfo: " + e.Message);
    Debug.Print("Status Code: " + e.ErrorCode);
    Debug.Print(e.StackTrace);
}
```

### Parameters

| Name | Type | Description | Notes |
|------|------|-------------|-------|
| **filter** | **string** | &lt;p&gt;Filter the list of files.&lt;/p&gt; | [optional]  |
| **recursive** | **bool?** | &lt;p&gt;Return search results recursively.&lt;/p&gt; | [optional] [default to false] |

### Return type

[**FileCollectionResponse**](FileCollectionResponse.md)

### Authorization

[OAuth2](../README.md#OAuth2), [basicAuth](../README.md#basicAuth)

### HTTP request headers

 - **Content-Type**: Not defined
 - **Accept**: application/json, application/xml


### HTTP response details
| Status code | Description | Response headers |
|-------------|-------------|------------------|
| **200** | &lt;p&gt;&lt;strong&gt;OK&lt;/strong&gt;&lt;/p&gt;&lt;p&gt;Folder list.&lt;/p&gt; |  -  |
| **400** | &lt;p&gt;&lt;strong&gt;Bad Request&lt;/strong&gt;&lt;/p&gt;&lt;p&gt;Invalid path.&lt;/p&gt; |  -  |
| **500** | &lt;p&gt;Internal Server Error.&lt;/p&gt; |  -  |

[[Back to top]](#) [[Back to API list]](../README.md#documentation-for-api-endpoints) [[Back to Model list]](../README.md#documentation-for-models) [[Back to README]](../README.md)

<a id="filesmoveresource"></a>
# **FilesMoveResource**
> void FilesMoveResource (FilePathDetail body, bool? overwrite = null)

Move or Rename File

<p>Either moves a file from source to destination, or renames a file or folder. Moving a folder is not supported. Renaming a folder is supported only if the folder is not in the applications directory.</p>

### Example
```csharp
using System.Collections.Generic;
using System.Diagnostics;
using EssSharp.Api;
using EssSharp.Client;
using EssSharp.Model;

namespace Example
{
    public class FilesMoveResourceExample
    {
        public static void Main()
        {
            Configuration config = new Configuration();
            config.BasePath = "/essbase/rest/v1";
            // Configure OAuth2 access token for authorization: OAuth2
            config.AccessToken = "YOUR_ACCESS_TOKEN";
            // Configure HTTP basic authorization: basicAuth
            config.Username = "YOUR_USERNAME";
            config.Password = "YOUR_PASSWORD";

            var apiInstance = new FilesApi(config);
            var body = new FilePathDetail(); // FilePathDetail | <p>File path details.</p>
            var overwrite = false;  // bool? | <p>Overwrite existing file. Only applicable for moving or renaming a file.</p> (optional)  (default to false)

            try
            {
                // Move or Rename File
                apiInstance.FilesMoveResource(body, overwrite);
            }
            catch (ApiException  e)
            {
                Debug.Print("Exception when calling FilesApi.FilesMoveResource: " + e.Message);
                Debug.Print("Status Code: " + e.ErrorCode);
                Debug.Print(e.StackTrace);
            }
        }
    }
}
```

#### Using the FilesMoveResourceWithHttpInfo variant
This returns an ApiResponse object which contains the response data, status code and headers.

```csharp
try
{
    // Move or Rename File
    apiInstance.FilesMoveResourceWithHttpInfo(body, overwrite);
}
catch (ApiException e)
{
    Debug.Print("Exception when calling FilesApi.FilesMoveResourceWithHttpInfo: " + e.Message);
    Debug.Print("Status Code: " + e.ErrorCode);
    Debug.Print(e.StackTrace);
}
```

### Parameters

| Name | Type | Description | Notes |
|------|------|-------------|-------|
| **body** | [**FilePathDetail**](FilePathDetail.md) | &lt;p&gt;File path details.&lt;/p&gt; |  |
| **overwrite** | **bool?** | &lt;p&gt;Overwrite existing file. Only applicable for moving or renaming a file.&lt;/p&gt; | [optional] [default to false] |

### Return type

void (empty response body)

### Authorization

[OAuth2](../README.md#OAuth2), [basicAuth](../README.md#basicAuth)

### HTTP request headers

 - **Content-Type**: application/json, application/xml
 - **Accept**: Not defined


### HTTP response details
| Status code | Description | Response headers |
|-------------|-------------|------------------|
| **200** | &lt;p&gt;&lt;strong&gt;OK&lt;/strong&gt;&lt;/p&gt;&lt;p&gt;The file operation completed successfully.&lt;/p&gt; |  -  |
| **400** | &lt;p&gt;&lt;strong&gt;Bad Request&lt;/strong&gt;&lt;/p&gt;&lt;p&gt;Logged in user may not have appropriate permissions.&lt;/p&gt; |  -  |
| **500** | &lt;p&gt;Internal Server Error.&lt;/p&gt; |  -  |

[[Back to top]](#) [[Back to API list]](../README.md#documentation-for-api-endpoints) [[Back to Model list]](../README.md#documentation-for-models) [[Back to README]](../README.md)

<a id="filesuploadcommit"></a>
# **FilesUploadCommit**
> CommitFilePartUploadResponse FilesUploadCommit (string path, string uploadId, Dictionary<string, string> body)

Commit Multipart File Upload

<p>Commit the upload of one or more parts from a multipart file upload. Include the part number and corresponding ETag (entity tag) value for each part.</p>

### Example
```csharp
using System.Collections.Generic;
using System.Diagnostics;
using EssSharp.Api;
using EssSharp.Client;
using EssSharp.Model;

namespace Example
{
    public class FilesUploadCommitExample
    {
        public static void Main()
        {
            Configuration config = new Configuration();
            config.BasePath = "/essbase/rest/v1";
            // Configure OAuth2 access token for authorization: OAuth2
            config.AccessToken = "YOUR_ACCESS_TOKEN";
            // Configure HTTP basic authorization: basicAuth
            config.Username = "YOUR_USERNAME";
            config.Password = "YOUR_PASSWORD";

            var apiInstance = new FilesApi(config);
            var path = "path_example";  // string | <p>Catalog path of the folder to which you want to upload the file.</p>
            var uploadId = "uploadId_example";  // string | <p>Upload ID of partial file upload initiation.</p>
            var body = new Dictionary<string, string>(); // Dictionary<string, string> | <p>Request body for committing a partial file upload. Must include an array of all part numbers and corresponding Etags (entity tags). Example: <code>{&quot;1&quot;:&quot;9ac601f6-cc23-437a-9a55-93d581a150e1&quot;,&quot;2&quot;:&quot;9ac601f6-cc23-437a-9a55-93d581a151e1&quot;}</code></p>

            try
            {
                // Commit Multipart File Upload
                CommitFilePartUploadResponse result = apiInstance.FilesUploadCommit(path, uploadId, body);
                Debug.WriteLine(result);
            }
            catch (ApiException  e)
            {
                Debug.Print("Exception when calling FilesApi.FilesUploadCommit: " + e.Message);
                Debug.Print("Status Code: " + e.ErrorCode);
                Debug.Print(e.StackTrace);
            }
        }
    }
}
```

#### Using the FilesUploadCommitWithHttpInfo variant
This returns an ApiResponse object which contains the response data, status code and headers.

```csharp
try
{
    // Commit Multipart File Upload
    ApiResponse<CommitFilePartUploadResponse> response = apiInstance.FilesUploadCommitWithHttpInfo(path, uploadId, body);
    Debug.Write("Status Code: " + response.StatusCode);
    Debug.Write("Response Headers: " + response.Headers);
    Debug.Write("Response Body: " + response.Data);
}
catch (ApiException e)
{
    Debug.Print("Exception when calling FilesApi.FilesUploadCommitWithHttpInfo: " + e.Message);
    Debug.Print("Status Code: " + e.ErrorCode);
    Debug.Print(e.StackTrace);
}
```

### Parameters

| Name | Type | Description | Notes |
|------|------|-------------|-------|
| **path** | **string** | &lt;p&gt;Catalog path of the folder to which you want to upload the file.&lt;/p&gt; |  |
| **uploadId** | **string** | &lt;p&gt;Upload ID of partial file upload initiation.&lt;/p&gt; |  |
| **body** | [**Dictionary&lt;string, string&gt;**](string.md) | &lt;p&gt;Request body for committing a partial file upload. Must include an array of all part numbers and corresponding Etags (entity tags). Example: &lt;code&gt;{&amp;quot;1&amp;quot;:&amp;quot;9ac601f6-cc23-437a-9a55-93d581a150e1&amp;quot;,&amp;quot;2&amp;quot;:&amp;quot;9ac601f6-cc23-437a-9a55-93d581a151e1&amp;quot;}&lt;/code&gt;&lt;/p&gt; |  |

### Return type

[**CommitFilePartUploadResponse**](CommitFilePartUploadResponse.md)

### Authorization

[OAuth2](../README.md#OAuth2), [basicAuth](../README.md#basicAuth)

### HTTP request headers

 - **Content-Type**: application/json, application/xml
 - **Accept**: application/json, application/xml


### HTTP response details
| Status code | Description | Response headers |
|-------------|-------------|------------------|
| **200** | &lt;p&gt;&lt;strong&gt;OK&lt;/strong&gt;&lt;/p&gt;&lt;p&gt;Returns ETag for the file.&lt;/p&gt;  |  -  |
| **400** | &lt;p&gt;&lt;strong&gt;Bad Request&lt;/strong&gt;&lt;/p&gt;&lt;p&gt;Error occurred while merging all the parts.&lt;/p&gt; |  -  |
| **500** | &lt;p&gt;Internal Server Error.&lt;/p&gt; |  -  |

[[Back to top]](#) [[Back to API list]](../README.md#documentation-for-api-endpoints) [[Back to Model list]](../README.md#documentation-for-models) [[Back to README]](../README.md)

<a id="filesuploadpart"></a>
# **FilesUploadPart**
> UploadFilePartResponse FilesUploadPart (string path, int partNum, string uploadId, System.IO.Stream stream)

Upload File Part

<p>Upload part of a file in a multipart file upload. You must have already initiated a multipart file upload. Provide the upload path, a part number (integer), and the unique upload ID that was returned from the Create Multipart File Upload operation.</p><p>Note: If multiple object parts are uploaded using the same upload ID and part number, the latest upload overwrites the previous.</p>

### Example
```csharp
using System.Collections.Generic;
using System.Diagnostics;
using EssSharp.Api;
using EssSharp.Client;
using EssSharp.Model;

namespace Example
{
    public class FilesUploadPartExample
    {
        public static void Main()
        {
            Configuration config = new Configuration();
            config.BasePath = "/essbase/rest/v1";
            // Configure OAuth2 access token for authorization: OAuth2
            config.AccessToken = "YOUR_ACCESS_TOKEN";
            // Configure HTTP basic authorization: basicAuth
            config.Username = "YOUR_USERNAME";
            config.Password = "YOUR_PASSWORD";

            var apiInstance = new FilesApi(config);
            var path = "path_example";  // string | <p>Catalog path of the folder to which you want to upload the file.</p>
            var partNum = 56;  // int | <p>Part number for partial file upload.</p>
            var uploadId = "uploadId_example";  // string | <p>Upload ID of partial file upload initiation.</p>
            var stream = new System.IO.MemoryStream(System.IO.File.ReadAllBytes("/path/to/file.txt"));  // System.IO.Stream | The bytes of the part to upload.

            try
            {
                // Upload File Part
                UploadFilePartResponse result = apiInstance.FilesUploadPart(path, partNum, uploadId, stream);
                Debug.WriteLine(result);
            }
            catch (ApiException  e)
            {
                Debug.Print("Exception when calling FilesApi.FilesUploadPart: " + e.Message);
                Debug.Print("Status Code: " + e.ErrorCode);
                Debug.Print(e.StackTrace);
            }
        }
    }
}
```

#### Using the FilesUploadPartWithHttpInfo variant
This returns an ApiResponse object which contains the response data, status code and headers.

```csharp
try
{
    // Upload File Part
    ApiResponse<UploadFilePartResponse> response = apiInstance.FilesUploadPartWithHttpInfo(path, partNum, uploadId, stream);
    Debug.Write("Status Code: " + response.StatusCode);
    Debug.Write("Response Headers: " + response.Headers);
    Debug.Write("Response Body: " + response.Data);
}
catch (ApiException e)
{
    Debug.Print("Exception when calling FilesApi.FilesUploadPartWithHttpInfo: " + e.Message);
    Debug.Print("Status Code: " + e.ErrorCode);
    Debug.Print(e.StackTrace);
}
```

### Parameters

| Name | Type | Description | Notes |
|------|------|-------------|-------|
| **path** | **string** | &lt;p&gt;Catalog path of the folder to which you want to upload the file.&lt;/p&gt; |  |
| **partNum** | **int** | &lt;p&gt;Part number for partial file upload.&lt;/p&gt; |  |
| **uploadId** | **string** | &lt;p&gt;Upload ID of partial file upload initiation.&lt;/p&gt; |  |
| **stream** | **System.IO.Stream****System.IO.Stream** | The bytes of the part to upload. |  |

### Return type

[**UploadFilePartResponse**](UploadFilePartResponse.md)

### Authorization

[OAuth2](../README.md#OAuth2), [basicAuth](../README.md#basicAuth)

### HTTP request headers

 - **Content-Type**: application/octet-stream
 - **Accept**: application/json, application/xml


### HTTP response details
| Status code | Description | Response headers |
|-------------|-------------|------------------|
| **200** | &lt;p&gt;&lt;strong&gt;OK&lt;/strong&gt;&lt;/p&gt;&lt;p&gt;Returns a unique ETag (entity tag). Both the part number and corresponding ETag value for each part when commit the uploaded.&lt;/p&gt; |  -  |
| **400** | &lt;p&gt;&lt;strong&gt;Bad Request&lt;/strong&gt;&lt;/p&gt;&lt;p&gt;If any issue while uploading parts, it returns error and all parts get clean.&lt;/p&gt; |  -  |
| **500** | &lt;p&gt;Internal Server Error.&lt;/p&gt; |  -  |

[[Back to top]](#) [[Back to API list]](../README.md#documentation-for-api-endpoints) [[Back to Model list]](../README.md#documentation-for-models) [[Back to README]](../README.md)

<a id="getobjectstoreuri"></a>
# **GetObjectStoreURI**
> string GetObjectStoreURI (string path = null)



### Example
```csharp
using System.Collections.Generic;
using System.Diagnostics;
using EssSharp.Api;
using EssSharp.Client;
using EssSharp.Model;

namespace Example
{
    public class GetObjectStoreURIExample
    {
        public static void Main()
        {
            Configuration config = new Configuration();
            config.BasePath = "/essbase/rest/v1";
            // Configure OAuth2 access token for authorization: OAuth2
            config.AccessToken = "YOUR_ACCESS_TOKEN";
            // Configure HTTP basic authorization: basicAuth
            config.Username = "YOUR_USERNAME";
            config.Password = "YOUR_PASSWORD";

            var apiInstance = new FilesApi(config);
            var path = "path_example";  // string |  (optional) 

            try
            {
                string result = apiInstance.GetObjectStoreURI(path);
                Debug.WriteLine(result);
            }
            catch (ApiException  e)
            {
                Debug.Print("Exception when calling FilesApi.GetObjectStoreURI: " + e.Message);
                Debug.Print("Status Code: " + e.ErrorCode);
                Debug.Print(e.StackTrace);
            }
        }
    }
}
```

#### Using the GetObjectStoreURIWithHttpInfo variant
This returns an ApiResponse object which contains the response data, status code and headers.

```csharp
try
{
    ApiResponse<string> response = apiInstance.GetObjectStoreURIWithHttpInfo(path);
    Debug.Write("Status Code: " + response.StatusCode);
    Debug.Write("Response Headers: " + response.Headers);
    Debug.Write("Response Body: " + response.Data);
}
catch (ApiException e)
{
    Debug.Print("Exception when calling FilesApi.GetObjectStoreURIWithHttpInfo: " + e.Message);
    Debug.Print("Status Code: " + e.ErrorCode);
    Debug.Print(e.StackTrace);
}
```

### Parameters

| Name | Type | Description | Notes |
|------|------|-------------|-------|
| **path** | **string** |  | [optional]  |

### Return type

**string**

### Authorization

[OAuth2](../README.md#OAuth2), [basicAuth](../README.md#basicAuth)

### HTTP request headers

 - **Content-Type**: Not defined
 - **Accept**: text/plain, application/xml


### HTTP response details
| Status code | Description | Response headers |
|-------------|-------------|------------------|
| **0** | default response |  -  |

[[Back to top]](#) [[Back to API list]](../README.md#documentation-for-api-endpoints) [[Back to Model list]](../README.md#documentation-for-models) [[Back to README]](../README.md)

<a id="getuploadconfig"></a>
# **GetUploadConfig**
> UploadConfiguration GetUploadConfig (string path = null)



### Example
```csharp
using System.Collections.Generic;
using System.Diagnostics;
using EssSharp.Api;
using EssSharp.Client;
using EssSharp.Model;

namespace Example
{
    public class GetUploadConfigExample
    {
        public static void Main()
        {
            Configuration config = new Configuration();
            config.BasePath = "/essbase/rest/v1";
            // Configure OAuth2 access token for authorization: OAuth2
            config.AccessToken = "YOUR_ACCESS_TOKEN";
            // Configure HTTP basic authorization: basicAuth
            config.Username = "YOUR_USERNAME";
            config.Password = "YOUR_PASSWORD";

            var apiInstance = new FilesApi(config);
            var path = "\"\"";  // string | <p>Catalog path of the folder to which you want to upload the file.</p> (optional)  (default to "")

            try
            {
                UploadConfiguration result = apiInstance.GetUploadConfig(path);
                Debug.WriteLine(result);
            }
            catch (ApiException  e)
            {
                Debug.Print("Exception when calling FilesApi.GetUploadConfig: " + e.Message);
                Debug.Print("Status Code: " + e.ErrorCode);
                Debug.Print(e.StackTrace);
            }
        }
    }
}
```

#### Using the GetUploadConfigWithHttpInfo variant
This returns an ApiResponse object which contains the response data, status code and headers.

```csharp
try
{
    ApiResponse<UploadConfiguration> response = apiInstance.GetUploadConfigWithHttpInfo(path);
    Debug.Write("Status Code: " + response.StatusCode);
    Debug.Write("Response Headers: " + response.Headers);
    Debug.Write("Response Body: " + response.Data);
}
catch (ApiException e)
{
    Debug.Print("Exception when calling FilesApi.GetUploadConfigWithHttpInfo: " + e.Message);
    Debug.Print("Status Code: " + e.ErrorCode);
    Debug.Print(e.StackTrace);
}
```

### Parameters

| Name | Type | Description | Notes |
|------|------|-------------|-------|
| **path** | **string** | &lt;p&gt;Catalog path of the folder to which you want to upload the file.&lt;/p&gt; | [optional] [default to &quot;&quot;] |

### Return type

[**UploadConfiguration**](UploadConfiguration.md)

### Authorization

[OAuth2](../README.md#OAuth2), [basicAuth](../README.md#basicAuth)

### HTTP request headers

 - **Content-Type**: Not defined
 - **Accept**: application/json, application/xml


### HTTP response details
| Status code | Description | Response headers |
|-------------|-------------|------------------|
| **0** | default response |  -  |

[[Back to top]](#) [[Back to API list]](../README.md#documentation-for-api-endpoints) [[Back to Model list]](../README.md#documentation-for-models) [[Back to README]](../README.md)

