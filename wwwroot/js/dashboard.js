// Fire Detection Dashboard JavaScript

let currentJobId = null;
let pollingInterval = null;
let emergencyAlertSent = false; // Track if emergency alert has been triggered for this session

$(document).ready(function() {
    // Upload form submission
    $('#uploadForm').on('submit', function(e) {
        e.preventDefault();
        uploadVideo();
    });

    // Image upload form submission
    $('#imageUploadForm').on('submit', function(e) {
        e.preventDefault();
        uploadImage();
    });

    // Auto-start video processing is disabled - user can manually upload
    // autoStartVideoProcessing();
});

function autoStartVideoProcessing() {
    // Reset alert flag for new session
    emergencyAlertSent = false;
    
    // Fetch the video file and upload it automatically
    fetch('/FireVideo.mp4')
        .then(response => response.blob())
        .then(blob => {
            const file = new File([blob], 'FireVideo.mp4', { type: 'video/mp4' });
            uploadVideoFile(file);
        })
        .catch(error => {
            console.error('Error loading video:', error);
        });
}

function uploadVideoFile(file) {
    console.log('Auto-uploading video for processing...');

    const formData = new FormData();
    formData.append('file', file);

    // Upload video
    $.ajax({
        url: '/api/video/upload',
        type: 'POST',
        data: formData,
        processData: false,
        contentType: false,
        success: function(response) {
            console.log('✓ Video uploaded successfully:', response);
            currentJobId = response.jobId;
            
            // Start polling for status
            startStatusPolling();
        },
        error: function(xhr) {
            console.error('Upload error:', xhr);
        }
    });
}

function uploadVideo() {
    const fileInput = $('#videoFile')[0];
    const file = fileInput.files[0];

    if (!file) {
        showError('Please select a video file');
        return;
    }

    // Reset emergency alert flag for new upload
    emergencyAlertSent = false;

    // Show loading state
    $('#uploadBtn').prop('disabled', true);
    $('#uploadBtnText').text('Uploading...');
    $('#uploadSpinner').removeClass('d-none');
    $('#uploadStatus').html('');

    const formData = new FormData();
    formData.append('file', file);

    // Upload video
    $.ajax({
        url: '/api/video/upload',
        type: 'POST',
        data: formData,
        processData: false,
        contentType: false,
        success: function(response) {
            console.log('Upload success:', response);
            showSuccess('Video uploaded successfully! Processing started...');
            currentJobId = response.jobId;
            
            // Reset form
            $('#uploadForm')[0].reset();
            
            // Show processing section
            $('#processingFileName').text(response.fileName);
            $('#processingSection').removeClass('d-none');
            $('#resultsSection').removeClass('d-none');
            
            // Start polling for status
            startStatusPolling();
        },
        error: function(xhr) {
            console.error('Upload error:', xhr);
            const errorMsg = xhr.responseJSON?.error || 'Failed to upload video';
            showError(errorMsg);
        },
        complete: function() {
            $('#uploadBtn').prop('disabled', false);
            $('#uploadBtnText').text('Upload & Analyze');
            $('#uploadSpinner').addClass('d-none');
        }
    });
}

function startStatusPolling() {
    if (pollingInterval) {
        clearInterval(pollingInterval);
    }

    // Poll every 500ms for real-time updates
    pollingInterval = setInterval(function() {
        checkStatus();
    }, 500);

    // Check immediately
    checkStatus();
}

function checkStatus() {
    if (!currentJobId) return;

    $.ajax({
        url: `/api/video/status/${currentJobId}`,
        type: 'GET',
        success: function(data) {
            console.log('Status:', data);
            updateStatus(data);
            
            // If completed or failed, stop polling and get results
            if (data.status === 'Completed' || data.status === 'Failed') {
                clearInterval(pollingInterval);
                pollingInterval = null;
                
                if (data.status === 'Completed') {
                    loadResults();
                } else {
                    showError('Processing failed: ' + (data.errorMessage || 'Unknown error'));
                }
            }
        },
        error: function(xhr) {
            console.error('Status check error:', xhr);
        }
    });
}

function updateStatus(data) {
    // Update stats on main dashboard with real-time data
    const framesText = data.totalFrames > 0 
        ? `${data.framesAnalyzed}/${data.totalFrames}` 
        : (data.framesAnalyzed || Math.round(data.progress));
    $('#totalFrames').text(framesText);
    $('#fireDetections').text(data.detectionsCount);
    
    // Update progress bar if available
    const progressPercent = Math.round(data.progress);
    if (progressPercent > 0) {
        $('#progressBar').css('width', progressPercent + '%').attr('aria-valuenow', progressPercent);
    }
    
    // Show real-time detection as it happens
    if (data.detectionsCount > 0) {
        $('#systemStatus').text('ALERT!').removeClass('text-success').addClass('text-danger');
        $('#detectionAlert').fadeIn(100);
    } else {
        $('#systemStatus').text('MONITORING').removeClass('text-danger').addClass('text-success');
    }
    
    // Trigger emergency alert ONLY ONCE when first detection occurs
    if (data.detectionsCount > 0 && !emergencyAlertSent) {
        emergencyAlertSent = true;
        
        // Trigger emergency call animation ONCE
        makeEmergencyCalls();
        
        // Add to recent detections
        addRecentDetection();
        
        // Show API success notification ONCE
        showApiSuccessNotification();
    }
}

function showApiSuccessNotification() {
    // Create notification
    const notification = `
        <div class="alert alert-success alert-dismissible fade show position-fixed" 
             style="top: 20px; right: 20px; z-index: 10000; min-width: 350px; box-shadow: 0 10px 30px rgba(0,0,0,0.3);" 
             role="alert">
            <h5 class="alert-heading">
                <i class="fas fa-check-circle me-2"></i>Emergency Event Sent to Office
            </h5>
            <hr>
            <p class="mb-1"><strong>Location:</strong> Matrix Comsec R&D 1</p>
            <p class="mb-1"><strong>API Endpoint:</strong> Fire Alert System</p>
            <p class="mb-1"><strong>Phone Call:</strong> <span class="badge bg-info">Twilio Active</span></p>
            <p class="mb-1"><strong>Status:</strong> <span class="badge bg-success">Delivered</span></p>
            <p class="mb-0"><strong>Trigger:</strong> <span class="text-muted">Backend Automated</span></p>
            <button type="button" class="btn-close" data-bs-dismiss="alert"></button>
        </div>
    `;
    
    $('body').append(notification);
    
    // Auto-dismiss after 8 seconds
    setTimeout(function() {
        $('.alert-success').alert('close');
    }, 8000);
}

function loadResults() {
    if (!currentJobId) return;

    $.ajax({
        url: `/api/video/results/${currentJobId}`,
        type: 'GET',
        success: function(data) {
            console.log('Results:', data);
            displayResults(data);
        },
        error: function(xhr) {
            console.error('Results load error:', xhr);
            showError('Failed to load results');
        }
    });
}

function displayResults(data) {
    const container = $('#resultsContainer');
    
    if (!data.detections || data.detections.length === 0) {
        container.html('<p class="text-success"><strong>✓ No fire detected in this video</strong></p>');
        return;
    }

    let html = '<div class="table-responsive"><table class="table table-hover">';
    html += '<thead><tr>';
    html += '<th>Frame</th>';
    html += '<th>Time</th>';
    html += '<th>Class</th>';
    html += '<th>Confidence</th>';
    html += '<th>Preview</th>';
    html += '<th>Detected At</th>';
    html += '</tr></thead><tbody>';

    data.detections.forEach(function(detection) {
        html += '<tr>';
        html += `<td>${detection.frameNumber}</td>`;
        html += `<td>${detection.timeDisplay}</td>`;
        html += `<td><span class="badge bg-danger">${detection.className}</span></td>`;
        html += `<td>${detection.confidenceDisplay}</td>`;
        html += `<td><img src="${detection.imageUrl}" alt="Detection" style="height: 60px; cursor: pointer;" 
                     onclick="showImageModal('${detection.imageUrl}')"></td>`;
        html += `<td>${detection.detectedAt}</td>`;
        html += '</tr>';
    });

    html += '</tbody></table></div>';
    
    container.html(html);
}

function showImageModal(imageUrl) {
    // Simple modal display (can be enhanced with Bootstrap modal)
    window.open(imageUrl, '_blank', 'width=800,height=600');
}

function showSuccess(message) {
    $('#uploadStatus').html(`<div class="alert alert-success">${message}</div>`);
}

function showError(message) {
    $('#uploadStatus').html(`<div class="alert alert-danger">${message}</div>`);
}

// Emergency call simulation - AUTOMATIC!
function makeEmergencyCalls() {
    // Show visual indicators on both cards
    $('#fireCard').addClass('calling');
    $('#ambulanceCard').addClass('calling');
    $('#fireStatus').addClass('active');
    $('#ambulanceStatus').addClass('active');
    
    // Show calling overlay with voice message
    $('#callingText').text('AUTO-CALLING EMERGENCY SERVICES');
    $('#callingNumber').html('<strong style="font-size: 2rem;">101 & 108</strong>');
    $('#callingOverlay').fadeIn(400);
    
    // Simulate call duration (5 seconds)
    setTimeout(function() {
        $('#callingOverlay').fadeOut(400);
        $('#fireCard').removeClass('calling');
        $('#ambulanceCard').removeClass('calling');
        $('#fireStatus').removeClass('active');
        $('#ambulanceStatus').removeClass('active');
    }, 5000);
}

function addRecentDetection() {
    const now = new Date();
    const timeStr = now.toLocaleTimeString();
    const detection = `
        <div class="recent-detection-item">
            <div class="d-flex justify-content-between align-items-start">
                <div>
                    <strong style="color: #ff4500; font-size: 1.05rem;"><i class="fas fa-fire me-1"></i>Fire Detected!</strong>
                    <br><small class="detection-time"><i class="fas fa-clock me-1"></i>${timeStr}</small>
                    <br><small class="detection-location"><i class="fas fa-map-marker-alt me-1"></i>Matrix Comsec R&D 1</small>
                </div>
                <span class="badge bg-danger">HIGH</span>
            </div>
            <div class="mt-2">
                <small class="detection-alert-text"><i class="fas fa-phone-alt me-1"></i>Emergency services notified</small>
            </div>
        </div>
    `;
    
    if ($('#recentDetections p').length && $('#recentDetections p').text().includes('No detections')) {
        $('#recentDetections').html(detection);
    } else {
        $('#recentDetections').prepend(detection);
    }
    
    // Keep only last 5 detections
    $('#recentDetections .recent-detection-item').slice(5).remove();
}

// ===== IMAGE UPLOAD FUNCTIONS =====

function uploadImage() {
    const fileInput = $('#imageFile')[0];
    const file = fileInput.files[0];

    if (!file) {
        showImageError('Please select an image file');
        return;
    }

    // Reset emergency alert flag for new upload
    emergencyAlertSent = false;

    // Show loading state
    $('#imageUploadBtn').prop('disabled', true);
    $('#imageUploadBtnText').html('<i class="fas fa-spinner fa-spin me-2"></i>Analyzing...');
    $('#imageUploadSpinner').removeClass('d-none');
    $('#imageUploadStatus').html('');

    const formData = new FormData();
    formData.append('file', file);

    // Upload image for fire detection
    $.ajax({
        url: '/api/image/detect',
        type: 'POST',
        data: formData,
        processData: false,
        contentType: false,
        success: function(response) {
            console.log('Image detection response:', response);
            
            // Show image preview
            const reader = new FileReader();
            reader.onload = function(e) {
                $('#imagePreview').attr('src', e.target.result);
                $('#imagePreviewContainer').removeClass('d-none');
            };
            reader.readAsDataURL(file);

            if (response.fireDetected) {
                // Fire detected!
                console.log('🔥 FIRE DETECTED! Triggering emergency alerts...');
                showImageSuccess(`🔥 FIRE DETECTED! Confidence: ${(response.confidence * 100).toFixed(1)}%`);
                
                // Update stats
                $('#totalFrames').text('Image');
                $('#fireDetections').text('1');
                $('#systemStatus').text('ALERT!').removeClass('text-success').addClass('text-danger');
                $('#detectionAlert').fadeIn(300);
                
                // Always trigger emergency alerts for image detection (reset flag first)
                emergencyAlertSent = false;
                setTimeout(function() {
                    console.log('Triggering emergency calls and API notification...');
                    emergencyAlertSent = true;
                    makeEmergencyCalls();
                    addRecentDetection();
                    showApiSuccessNotification();
                }, 500); // Small delay to ensure UI updates first
            } else {
                console.log('No fire detected in image');
                showImageSuccess('✓ No fire detected in the image');
                $('#systemStatus').text('MONITORING').removeClass('text-danger').addClass('text-success');
                $('#detectionAlert').fadeOut(300);
            }
            
            // Reset form
            $('#imageUploadForm')[0].reset();
        },
        error: function(xhr) {
            console.error('Image detection error:', xhr);
            const errorMsg = xhr.responseJSON?.error || 'Failed to analyze image';
            showImageError(errorMsg);
        },
        complete: function() {
            $('#imageUploadBtn').prop('disabled', false);
            $('#imageUploadBtnText').html('<i class="fas fa-search me-2"></i>Detect Fire');
            $('#imageUploadSpinner').addClass('d-none');
        }
    });
}

function showImageSuccess(message) {
    $('#imageUploadStatus').html(`<div class="alert alert-success mt-2">${message}</div>`);
    // Don't auto-hide success messages, let user dismiss them
}

function showImageError(message) {
    $('#imageUploadStatus').html(`<div class="alert alert-danger mt-2">${message}</div>`);
}
